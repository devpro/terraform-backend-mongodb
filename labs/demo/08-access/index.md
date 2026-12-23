# Who can read a state

A state contains passwords, so the last question is who can read it.
This step asks the backend, then the database.

## The backend checks each request

1. Ask for the state of the shop as Alice, and print only the status.
   The answer must be `200`:

   <!-- verify: timeout=30 expect="200" -->

   ```bash exec target=docker console=alice
   curl -s -o /dev/null -w '%{http_code}\n' -u "$TF_HTTP_USERNAME:$TF_HTTP_PASSWORD" http://127.0.0.1:9001/web/state/shop
   ```

2. Ask for it as Carol, who has a correct login in another team.
   The answer must be `401`:

   <!-- verify: timeout=30 expect="401" -->

   ```bash exec target=docker console=alice
   CAROL_PASSWORD=$(cat ~/lab/secrets/carol.txt)
   curl -s -o /dev/null -w '%{http_code}\n' -u "carol:$CAROL_PASSWORD" http://127.0.0.1:9001/web/state/shop
   ```

3. Look at the users in MongoDB.
   The database contains a BCrypt hash, and not the password:

   <!-- verify: timeout=30 expect="tenant: 'data'" -->

   ```bash exec target=docker console=alice
   docker exec mongodb mongosh --quiet tfbackend --eval 'db.user.find({}, { _id: 0 })'
   ```

## The database shows everything

1. Read the password of the shop directly in the database:

   <!-- verify: timeout=30 expect="project: 'shop'" -->

   ```bash exec target=docker console=alice
   docker exec mongodb mongosh --quiet tfbackend --eval '
     db.tf_state.aggregate([
       { $unwind: "$value.resources" },
       { $match: { "value.resources.type": "random_password" } },
       { $unwind: "$value.resources.instances" },
       { $project: { _id: 0, project: "$name",
           secret: "$value.resources.instances.attributes.result" } }
     ])'
   ```

> [!WARNING]
> The state is a normal document, so a person who can read the database can read the secrets in it.
> The protection is the work of MongoDB: a login for each application, a private network, and an encrypted disk.
> Terraform also has [write-only arguments](https://developer.hashicorp.com/terraform/language/manage-sensitive-data), which keep a secret out of the state.
