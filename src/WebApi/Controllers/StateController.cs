using System.Text.Json;
using Devpro.TerraformBackend.Domain.Exceptions;
using Devpro.TerraformBackend.Domain.Models;
using Devpro.TerraformBackend.Domain.Repositories;
using Devpro.TerraformBackend.WebApi.Filters;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace Devpro.TerraformBackend.WebApi.Controllers;

[Authorize]
[ApiController]
[Route("{tenant}/state/{name}")]
[TypeFilter(typeof(TenantAuthorizationFilter))]
public class StateController(IStateRepository stateRepository, IStateLockRepository stateLockRepository)
    : ControllerBase
{
    private const string MessageStateIsLocked = "The state is locked.";

    /// <summary>
    /// GET /:tenant/state/:name, answering the raw state JSON.
    /// </summary>
    [HttpGet("", Name = "GetState")]
    [Produces("text/plain")]
    [ProducesResponseType(200)]
    [ProducesResponseType(404)]
    public async Task<IActionResult> FindOne(string tenant, string name, CancellationToken cancellationToken)
    {
        var state = await stateRepository.FindOneAsync(tenant, name, cancellationToken);
        if (string.IsNullOrEmpty(state))
        {
            return NotFound();
        }

        return Ok(state);
    }

    /// <summary>
    /// POST /:tenant/state/:name?ID=:lockId, an upsert.
    /// </summary>
    [HttpPost("", Name = "CreateState")]
    [Consumes("application/json", "text/json")]
    [ProducesResponseType(200)]
    [ProducesResponseType(400)]
    [ProducesResponseType(409)]
    [ProducesResponseType(413)]
    [ProducesResponseType(423)]
    public async Task<IActionResult> Create(string tenant, string name, [FromBody] object input, CancellationToken cancellationToken, [FromQuery(Name = "ID")] string? lockId = "")
    {
        var existingLock = await stateLockRepository.FindOneAsync(tenant, name, cancellationToken);
        if (existingLock != null && string.IsNullOrEmpty(lockId)) return StatusCode(423, new { Message = MessageStateIsLocked });
        if (existingLock != null && existingLock.Id != lockId) return Conflict(existingLock);

        var jsonInput = JsonSerializer.Serialize(input);

        try
        {
            await stateRepository.CreateAsync(tenant, name, jsonInput, cancellationToken);
        }
        catch (StateTooLargeException exception)
        {
            return StatusCode(StatusCodes.Status413PayloadTooLarge, new { Message = exception.Message });
        }
        catch (JsonException exception)
        {
            return BadRequest(new { Message = exception.Message });
        }

        return Ok();
    }

    /// <summary>
    /// DELETE /:tenant/state/:name?ID=:lockId
    /// </summary>
    [HttpDelete("", Name = "DeleteState")]
    [ProducesResponseType(200)]
    [ProducesResponseType(409)]
    [ProducesResponseType(423)]
    public async Task<IActionResult> Delete(string tenant, string name, CancellationToken cancellationToken, [FromQuery(Name = "ID")] string? lockId = "")
    {
        var existingLock = await stateLockRepository.FindOneAsync(tenant, name, cancellationToken);
        if (existingLock != null && string.IsNullOrEmpty(lockId)) return StatusCode(423, new { Message = MessageStateIsLocked });
        if (existingLock != null && existingLock.Id != lockId) return Conflict(existingLock);

        await stateRepository.DeleteAsync(tenant, name, cancellationToken);
        return Ok();
    }

    /// <summary>
    /// POST /:tenant/state/:name/lock
    /// </summary>
    [HttpPost("lock", Name = "CreateStateLock")]
    [Consumes("application/json", "text/json")]
    [Produces("application/json")]
    [ProducesResponseType(200)]
    [ProducesResponseType(409)]
    public async Task<IActionResult> Lock(string tenant, string name, StateLockModel input, CancellationToken cancellationToken)
    {
        var existingLock = await stateLockRepository.FindOneAsync(tenant, name, cancellationToken);
        if (existingLock != null && existingLock.Id != input.Id) return Conflict(existingLock);
        if (existingLock != null) return Ok(existingLock);

        input.Tenant = tenant;
        input.Name = name;
        var entry = await stateLockRepository.CreateAsync(input, cancellationToken);
        if (entry == null)
        {
            // returns the existing lock when another run acquired it between the check above and the insert
            var concurrentLock = await stateLockRepository.FindOneAsync(tenant, name, cancellationToken);
            return Conflict(concurrentLock ?? input);
        }

        return Ok(entry);
    }

    /// <summary>
    /// DELETE /:tenant/state/:name/lock
    /// <para>
    /// An empty body releases the lock whatever its ID, because it is what <c>terraform force-unlock</c> sends:
    /// its client keeps only a lock that it took itself, so the ID typed by the user never reaches the backend.
    /// A body without a lock ID stays refused, so that a faulty client does not release the lock of another run.
    /// </para>
    /// </summary>
    [HttpDelete("lock", Name = "DeleteStateLock")]
    [Consumes("application/json", "text/json")]
    [Produces("application/json")]
    [ProducesResponseType(200)]
    [ProducesResponseType(409)]
    [ProducesResponseType(423)]
    public async Task<IActionResult> Unlock(string tenant, string name, [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] StateLockModel? input, CancellationToken cancellationToken)
    {
        var existingLock = await stateLockRepository.FindOneAsync(tenant, name, cancellationToken);
        if (existingLock == null) return Ok();
        if (input != null && string.IsNullOrEmpty(input.Id)) return StatusCode(423, new { Message = MessageStateIsLocked });
        if (input != null && existingLock.Id != input.Id) return Conflict(existingLock);

        // deletes the lock read above and no other, so that a lock taken in the meantime by another run stays
        await stateLockRepository.DeleteAsync(existingLock, cancellationToken);
        return Ok();
    }
}
