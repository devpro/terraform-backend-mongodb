# Two changes at once

Alice and Bob now share the state, so they can also change it at the same moment.
Terraform asks the backend for a **lock** before each change, and the backend gives only one lock for each state.

## Alice starts an upgrade

1. In the terminal of Alice, change the version of nginx in the code:

   <!-- verify: expect="nginx:1.31" -->

   ```bash exec target=docker console=alice
   cd ~/lab/alice/shop && source ~/lab/alice/shop.env
   sed -i "s/${NGINX_OLD}/${NGINX_NEW}/" main.tf && grep nginx: main.tf
   ```

2. Start the upgrade, and do not answer the question.
   Alice reads the plan, and Terraform keeps the lock while it waits.
   `< /dev/tty` tells Terraform to read the answer from this terminal:

   <!-- verify: requires=network timeout=120 until="Enter a value:" -->

   ```bash exec target=docker console=alice
   terraform apply < /dev/tty
   ```

## Bob must wait

1. In the terminal of Bob, start a change.
   Terraform refuses, and it shows who has the lock, since when, and for which operation:

   <!-- verify: requires=network timeout=60 expect="Error acquiring the state lock" -->

   ```bash exec target=docker console=bob
   cd ~/lab/bob/shop && source ~/lab/bob/shop.env
   terraform apply -input=false -auto-approve || true
   ```

2. Look at the lock in MongoDB.
   It is one document in the collection `tf_state_lock`:

   <!-- verify: timeout=30 expect="OperationTypeApply" -->

   ```bash exec target=docker console=bob
   docker exec mongodb mongosh --quiet tfbackend --eval 'db.tf_state_lock.find()'
   ```

> [!NOTE]
> Alice and Bob share one machine in this lab, so `Who` is `root@docker` for both.
> On two laptops, it is the name of the user and of the laptop.

## Alice stops, then finishes

1. Alice prefers to check something first, so she stops with **Ctrl+C**.
   Terraform gives the lock back:

   <!-- verify: timeout=60 -->

   ```bash exec target=docker console=alice signal=INT
   ```

2. Count the locks.
   The answer must be `0`:

   <!-- verify: timeout=30 expect="0" -->

   ```bash exec target=docker console=bob
   docker exec mongodb mongosh --quiet tfbackend --eval 'db.tf_state_lock.countDocuments()'
   ```

3. Alice runs the upgrade again, and this time she accepts it.
   Terraform replaces the image and the container:

   <!-- verify: requires=network timeout=120 expect="Apply complete!" -->

   ```bash exec target=docker console=alice
   terraform apply -input=false -auto-approve
   ```

## What changed

The collection `tf_state` always contains the last version of the state.
For each change, the backend also computes the difference with the version before, and it keeps it in `tf_state_history`.

1. List the changes of the shop.
   Each change is a list of operations on the state, in the format [JSON Patch](https://datatracker.ietf.org/doc/html/rfc6902).
   The query prints the date, then the operation and the path of each one:

   <!-- verify: timeout=60 expect="replace /serial" -->

   ```bash exec target=docker console=alice
   docker exec mongodb mongosh --quiet tfbackend --eval '
     db.tf_state_history.find({ tenant: "web", name: "shop" }).forEach(change => {
       print(change.created_at);
       JSON.parse(change.upgrade).forEach(step => print("  ", step.op, step.path));
     })'
   ```

> [!NOTE]
> The history shows what changed and when, but it does not say who made the change.
> No command restores an old version yet, so a backup of MongoDB is still necessary.
