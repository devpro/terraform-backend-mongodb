# What to remember

- The state is the memory of Terraform, and a team needs one state for each project.
- A lock protects the state when two people work at the same time.
- This backend stores each state as a document, so one query reads all the projects.
- One command moves a state to the backend, and nothing stops.
- The state contains secrets, so the database needs the same care as a password store.

---

## What the lab showed

Question                           | With the local file          | With the backend
-----------------------------------|------------------------------|---------------------------------------
What does Terraform plan for Bob?  | 3 resources to create        | No changes
Two changes at the same time?      | Nothing stops them           | The second one is refused, with a name
Which project uses nginx 1.30?     | Somebody must open each file | One query answers `blog`
Can the team `data` read the shop? | It depends on the laptop     | No, the status is `401`
Where is the password of the shop? | In clear in the file         | In clear in the database

---

## Commands for each day

Task                              | Command
----------------------------------|--------------------------------------
Move a state to the backend       | `terraform init -migrate-state`
Connect a new laptop              | `terraform init`
Save a copy before a risky change | `terraform state pull > copy.tfstate`
Wait for the lock, and not fail   | `terraform apply -lock-timeout=5m`
Create a user                     | `tfbeadm create-user <user> <tenant>`

---

## Remove the lock of a dead run

The command `terraform force-unlock` fails with this backend, so the lock is deleted with a request.
The identifier is in the error message of Terraform, on the line `ID`.

1. Ask the person on the line `Who` if the run is really dead.
2. Delete the lock:

   ```bash
   curl --request DELETE --user "$TF_HTTP_USERNAME:$TF_HTTP_PASSWORD" \
     --header 'Content-Type: application/json' --data '{"ID": "<lock-id>"}' "$TF_HTTP_UNLOCK_ADDRESS"
   ```

---

## When it does not work

Symptom                                    | What to check
-------------------------------------------|------------------------------------------------------------------------------------
`Error acquiring the state lock`           | The line `Who`. This person is working, or their run crashed.
The status `401`                           | The password, then the tenant in the address.
The status `401` after ten wrong passwords | The pause of five minutes, because the backend refuses this user from this address.
The backend redirects to HTTPS             | The option `Features__IsHttpsRedirectionEnabled`, when a proxy already adds HTTPS.
The status `413`                           | The size of the state. A project of 16 MB must become several projects.
Terraform does not lock                    | The variable `TF_HTTP_LOCK_ADDRESS`, because Terraform does not lock without it.

---

## How to start

1. Start the backend on a laptop with Docker Compose, as the [quickstart](https://tfbackend-mongodb.devpro.fr/quickstart/) shows.
2. Move the state of a small test project, and ask a colleague to run `terraform plan`.
3. Install it for the team with the [Helm chart](https://tfbackend-mongodb.devpro.fr/setup/#kubernetes), behind HTTPS.
4. Give one login to each pipeline, then move the projects one by one.
5. Write the first query that helps the team, for example the versions of all the images.

---

## Good practices

- Make the passwords at random, and keep them in a secret manager.
- Put the login in the variables `TF_HTTP_*`, and never in the code.
- Use one state for each project and each environment, so that a mistake stays small.
- Give a read-only MongoDB user to the applications that query the states.
- Back up MongoDB, and test that the backup works.
- Encrypt the disk of the database and of its backups.

---

## Next

- The [documentation](https://tfbackend-mongodb.devpro.fr/) covers the setup, the options and the architecture.
- The [repository](https://github.com/devpro/terraform-backend-mongodb) has the code and three sample projects.
- An [issue](https://github.com/devpro/terraform-backend-mongodb/issues) is the best place for a question or an idea.
