using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Devpro.TerraformBackend.Infrastructure.MongoDb.History;
using Microsoft.Extensions.Logging;
using MongoDB.Bson;
using MongoDB.Driver;

namespace Devpro.TerraformBackend.Infrastructure.MongoDb.Repositories;

/// <summary>
/// The writes whose change to <c>tf_state_history</c> is still to be computed, one document per write.
/// <para>
/// An entry holds the version the write replaced, never the new one, so that it stays within the 16 MB document limit: the replaced version already fitted in <c>tf_state</c>.
/// The new version is the value of the next entry of the same state, or the current <c>tf_state</c> document when there is none.
/// </para>
/// <para>
/// Entries of one state are ordered by the Terraform <c>serial</c> of the version they hold, then by <c>saved_at</c>,
/// so the order does not depend on the clocks of the replicas that wrote them.
/// A state without a numeric serial is stored with <c>-1</c> and ordered by <c>saved_at</c> alone.
/// </para>
/// </summary>
public class StateHistoryQueueRepository : RepositoryBase
{
    public const string StatusPending = "pending";

    public const string StatusProcessing = "processing";

    /// <summary>
    /// Set aside: the worker ignores the entry, which stays for inspection until an operator sets it back to pending.
    /// </summary>
    public const string StatusFailed = "failed";

    internal const string StateIdField = "state_id";

    internal const string SerialField = "serial";

    internal const string SavedAtField = "saved_at";

    internal const string StatusField = "status";

    internal const string AttemptsField = "attempts";

    internal const string ValueField = "value";

    private static readonly SortDefinition<BsonDocument> VersionOrder = Builders<BsonDocument>.Sort
        .Ascending(SerialField).Ascending(SavedAtField).Ascending("_id");

    private static readonly ProjectionDefinition<BsonDocument> WithoutValue = Builders<BsonDocument>.Projection
        .Exclude(ValueField);

    private readonly IMongoCollection<BsonDocument> _bsonCollection;

    public StateHistoryQueueRepository(IMongoDatabase mongoDatabase, ILogger<StateHistoryQueueRepository> logger)
        : base(mongoDatabase, logger)
    {
        _bsonCollection = GetCollection<BsonDocument>();
    }

    protected override string CollectionName => "tf_state_history_queue";

    /// <summary>
    /// Queues the change of one write, within the session of the state write when the server runs transactions.
    /// Returns false when the entry does not fit in a document, which loses that one history entry rather than the state write.
    /// </summary>
    public async Task<bool> EnqueueAsync(IClientSessionHandle? session, ObjectId stateId, string tenant, string name,
        DateTime savedAt, BsonValue replacedValue, CancellationToken cancellationToken)
    {
        var serial = GetSerial(replacedValue);
        var document = new BsonDocument
        {
            ["_id"] = ObjectId.GenerateNewId(),
            ["tenant"] = tenant,
            ["name"] = name,
            [StateIdField] = stateId,
            [SerialField] = serial,
            [SavedAtField] = new BsonDateTime(savedAt),
            [StatusField] = StatusPending,
            [AttemptsField] = 0,
            [ValueField] = replacedValue
        };

        try
        {
            if (session == null)
            {
                await _bsonCollection.InsertOneAsync(document, cancellationToken: cancellationToken);
            }
            else
            {
                await _bsonCollection.InsertOneAsync(session, document, cancellationToken: cancellationToken);
            }

            return true;
        }
        catch (FormatException exception)
        {
            // drops only the queue entry when the driver refuses an oversized document before sending it, leaving the state write transaction unaffected
            StateHistoryTelemetry.Failed.Add(1, new KeyValuePair<string, object?>("reason", "entry_too_large"));
            Logger.LogError(exception,
                "History entry not recorded for state {Tenant}/{Name}: the version this write replaced, at serial {Serial}, " +
                "is too close to the 16 MB document limit to fit in tf_state_history_queue with the fields of a queue entry. " +
                "The new state is saved and served as usual, only the change from the replaced version is missing from tf_state_history.",
                tenant, name, serial);
            return false;
        }
    }

    /// <summary>
    /// Entries a worker may claim, oldest first, without their value: pending ones, and processing ones whose claim has expired.
    /// </summary>
    public async Task<List<BsonDocument>> FindClaimableAsync(DateTime now, StateHistoryOptions options, string? tenant, string? name,
        int limit, CancellationToken cancellationToken)
    {
        var filter = Builders<BsonDocument>.Filter.And(
            Unfinished(now, options),
            Builders<BsonDocument>.Filter.Lt(AttemptsField, options.MaxAttempts),
            StateFilter(tenant, name));
        return await _bsonCollection.Find(filter)
            .Project(WithoutValue)
            .Sort(Builders<BsonDocument>.Sort.Ascending(SavedAtField))
            .Limit(limit)
            .ToListAsync(cancellationToken);
    }

    /// <summary>
    /// Entries claimed as often as allowed without ever finishing, which is what a diff that kills the process looks like.
    /// </summary>
    public async Task<List<BsonDocument>> FindAbandonedAsync(DateTime now, StateHistoryOptions options, string? tenant, string? name,
        CancellationToken cancellationToken)
    {
        var filter = Builders<BsonDocument>.Filter.And(
            Unfinished(now, options),
            Builders<BsonDocument>.Filter.Gte(AttemptsField, options.MaxAttempts),
            StateFilter(tenant, name));
        return await _bsonCollection.Find(filter)
            .Project(WithoutValue)
            .ToListAsync(cancellationToken);
    }

    /// <summary>
    /// The first entry of a state not set aside, the only one of that state a worker may claim, so the changes of one state are computed in order.
    /// </summary>
    public async Task<BsonDocument?> FindFirstOfStateAsync(string tenant, string name, CancellationToken cancellationToken)
    {
        var filter = Builders<BsonDocument>.Filter.And(
            GetFilter(tenant, name),
            Builders<BsonDocument>.Filter.Ne(StatusField, StatusFailed));
        return await _bsonCollection.Find(filter)
            .Project(WithoutValue)
            .Sort(VersionOrder)
            .FirstOrDefaultAsync(cancellationToken);
    }

    /// <summary>
    /// Claims an entry for this worker, provided no other worker changed it since it was read.
    /// Returns the entry with its value, or null when another worker was first.
    /// </summary>
    public async Task<BsonDocument?> TryClaimAsync(BsonDocument entry, DateTime now, CancellationToken cancellationToken)
    {
        var filter = Builders<BsonDocument>.Filter.And(
            Builders<BsonDocument>.Filter.Eq("_id", entry["_id"]),
            Builders<BsonDocument>.Filter.Eq(StatusField, entry[StatusField]),
            Builders<BsonDocument>.Filter.Eq(AttemptsField, entry[AttemptsField]));
        var update = Builders<BsonDocument>.Update
            .Set(StatusField, StatusProcessing)
            .Set("claimed_at", new BsonDateTime(now))
            .Inc(AttemptsField, 1);
        return await _bsonCollection.FindOneAndUpdateAsync(filter, update,
            new FindOneAndUpdateOptions<BsonDocument> { ReturnDocument = ReturnDocument.After },
            cancellationToken);
    }

    /// <summary>
    /// The version that followed the one an entry holds, when a later write of the same state is queued too.
    /// </summary>
    public async Task<BsonValue?> FindNextValueAsync(BsonDocument entry, CancellationToken cancellationToken)
    {
        var serial = entry[SerialField];
        var savedAt = entry[SavedAtField];
        var filter = Builders<BsonDocument>.Filter.And(
            GetFilter(entry["tenant"].AsString, entry["name"].AsString),
            Builders<BsonDocument>.Filter.Or(
                Builders<BsonDocument>.Filter.Gt(SerialField, serial),
                Builders<BsonDocument>.Filter.And(
                    Builders<BsonDocument>.Filter.Eq(SerialField, serial),
                    Builders<BsonDocument>.Filter.Gt(SavedAtField, savedAt)),
                Builders<BsonDocument>.Filter.And(
                    Builders<BsonDocument>.Filter.Eq(SerialField, serial),
                    Builders<BsonDocument>.Filter.Eq(SavedAtField, savedAt),
                    Builders<BsonDocument>.Filter.Gt("_id", entry["_id"]))));
        var next = await _bsonCollection.Find(filter)
            .Project(Builders<BsonDocument>.Projection.Include(ValueField))
            .Sort(VersionOrder)
            .FirstOrDefaultAsync(cancellationToken);
        return next?[ValueField];
    }

    /// <summary>
    /// Gives every entry of a state the tenant and the name the state has now, set aside entries included.
    /// </summary>
    public async Task MoveStateAsync(ObjectId stateId, string tenant, string name, CancellationToken cancellationToken)
    {
        var update = Builders<BsonDocument>.Update
            .Set("tenant", tenant)
            .Set("name", name);
        await _bsonCollection.UpdateManyAsync(Builders<BsonDocument>.Filter.Eq(StateIdField, stateId), update,
            cancellationToken: cancellationToken);
    }

    public async Task DeleteAsync(ObjectId id, CancellationToken cancellationToken) =>
        await _bsonCollection.DeleteOneAsync(Builders<BsonDocument>.Filter.Eq("_id", id), cancellationToken);

    public async Task MarkFailedAsync(ObjectId id, string error, CancellationToken cancellationToken)
    {
        var update = Builders<BsonDocument>.Update
            .Set(StatusField, StatusFailed)
            .Set("error", error);
        await _bsonCollection.UpdateOneAsync(Builders<BsonDocument>.Filter.Eq("_id", id), update, cancellationToken: cancellationToken);
    }

    /// <summary>
    /// Hands a claimed entry back to the queue, without counting the attempt when the worker is only stopping.
    /// </summary>
    public async Task ReleaseAsync(ObjectId id, bool countAttempt, CancellationToken cancellationToken)
    {
        var update = Builders<BsonDocument>.Update
            .Set(StatusField, StatusPending)
            .Unset("claimed_at");
        if (!countAttempt)
        {
            update = update.Inc(AttemptsField, -1);
        }

        await _bsonCollection.UpdateOneAsync(
            Builders<BsonDocument>.Filter.And(
                Builders<BsonDocument>.Filter.Eq("_id", id),
                Builders<BsonDocument>.Filter.Eq(StatusField, StatusProcessing)),
            update, cancellationToken: cancellationToken);
    }

    private static long GetSerial(BsonValue value) =>
        value is BsonDocument document && document.TryGetValue("serial", out var serial) && serial.IsNumeric
            ? serial.ToInt64()
            : -1;

    private static FilterDefinition<BsonDocument> Unfinished(DateTime now, StateHistoryOptions options) =>
        Builders<BsonDocument>.Filter.Or(
            Builders<BsonDocument>.Filter.Eq(StatusField, StatusPending),
            Builders<BsonDocument>.Filter.And(
                Builders<BsonDocument>.Filter.Eq(StatusField, StatusProcessing),
                Builders<BsonDocument>.Filter.Lt("claimed_at", new BsonDateTime(now - options.ClaimTimeout))));

    private static FilterDefinition<BsonDocument> StateFilter(string? tenant, string? name) =>
        tenant == null || name == null
            ? Builders<BsonDocument>.Filter.Empty
            : GetFilter(tenant, name);
}
