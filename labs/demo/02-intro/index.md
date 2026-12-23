# Terraform Backend MongoDB

One home for the Terraform states of a team, which every project can share, lock and query.

First **why**, then **how**, then **what**.

---

## Terraform has a memory

- Terraform compares the code with the **state**, the list of everything that it created.
- The state connects each resource of the code to the real object, for example to the identifier of a server.
- Without the state, Terraform [does not know](https://developer.hashicorp.com/terraform/language/state/purpose) that the server exists.
- By default, the state is a file named `terraform.tfstate`, in the folder of the person who runs the command.

---

## Why: one file does not work for a team

![On the left, Alice has a state file with three resources and Bob has none, so Terraform tries to create the shop again for Bob and fails; on the right, Alice and Bob read and write the same state in MongoDB, which describes the shop](../assets/sharing-dark.svg#gh-dark-mode-only)
![On the left, Alice has a state file with three resources and Bob has none, so Terraform tries to create the shop again for Bob and fails; on the right, Alice and Bob read and write the same state in MongoDB, which describes the shop](../assets/sharing.svg#gh-light-mode-only)

---

## Why: what a team needs

Need                           | A file on a laptop                 | A shared backend
-------------------------------|------------------------------------|---------------------------------------
Everybody sees the same state  | The file is on one laptop.         | The state is at one address.
Two changes never mix          | Nothing protects two laptops.      | The first person holds a lock.
A lost laptop is not a problem | The state is lost with it.         | The state is in a replicated database.
The secrets stay private       | The passwords are in a plain file. | A login protects each request.

---

## Why: the state is also an inventory

- The states of a company list its servers, its networks, its images and their versions.
- "Which projects still use this old version?" is a question that they can answer.
- A bucket stores each state as a closed file, so a script must download and read all of them.
- A state is JSON, and MongoDB is a database of JSON documents.

> The idea of this project is to store the state as a document that other programs can query.

---

## How: two standards and one small service

![Terraform or OpenTofu, on a laptop or in a pipeline, sends the state to the backend over HTTPS and changes the infrastructure; in the backend, the login checks the user collection, the API locks in tf_state_lock and reads and writes tf_state, and the history worker writes tf_state_history; other applications query tf_state directly in MongoDB](../assets/architecture-dark.svg#gh-dark-mode-only)
![Terraform or OpenTofu, on a laptop or in a pipeline, sends the state to the backend over HTTPS and changes the infrastructure; in the backend, the login checks the user collection, the API locks in tf_state_lock and reads and writes tf_state, and the history worker writes tf_state_history; other applications query tf_state directly in MongoDB](../assets/architecture.svg#gh-light-mode-only)

---

## How: one change, step by step

![Alice takes the lock and reads the state; Bob asks for the lock and receives 409 with the lock of Alice; Alice changes the infrastructure, writes the new state with the identifier of the lock, then deletes the lock; the backend adds the change to the history after its answer](../assets/apply-dark.svg#gh-dark-mode-only)
![Alice takes the lock and reads the state; Bob asks for the lock and receives 409 with the lock of Alice; Alice changes the infrastructure, writes the new state with the identifier of the lock, then deletes the lock; the backend adds the change to the history after its answer](../assets/apply.svg#gh-light-mode-only)

---

## How: a document, and not a file

![A document of tf_state for the project blog: the backend adds the tenant, the name and the date, Terraform writes the value with the same fields as in terraform.tfstate, and a query on the name of the image finds the project blog](../assets/document-dark.svg#gh-dark-mode-only)
![A document of tf_state for the project blog: the backend adds the tenant, the name and the date, Terraform writes the value with the same fields as in terraform.tfstate, and a query on the name of the image finds the project blog](../assets/document.svg#gh-light-mode-only)

---

## What it is

Subject      | Answer
-------------|------------------------------------------------------------------------------------------------------------------------------------------------
The program  | One container of about 440 MB, written in C# with ASP.NET Core, on the SUSE base image
The protocol | The [`http` backend](https://developer.hashicorp.com/terraform/language/backend/http) of Terraform and OpenTofu, without a plugin
The database | MongoDB on a server, in Kubernetes, or in Atlas
The teams    | One tenant for each team, and a login for each person or pipeline
The licence  | [AGPL 3.0](https://github.com/devpro/terraform-backend-mongodb/blob/main/LICENSE), open source
The packages | An image on [Docker Hub](https://hub.docker.com/r/devprofr/terraform-backend-mongodb) and a [Helm chart](https://github.com/devpro/helm-charts)

---

## Trade-offs

- The team runs one more service, and a database, with their updates and their backups.
- The `http` backend has no [workspaces](https://developer.hashicorp.com/terraform/language/state/workspaces), so each environment has its own address.
- The protocol accepts a user and a password, and not a single sign-on.
- A state cannot be larger than [16 MB](https://www.mongodb.com/docs/manual/reference/limits/), the limit of a MongoDB document.
  The backend refuses a larger one with the status `413`.

---

## Risks

- **The secrets are readable in the database.** The state contains passwords in clear, so MongoDB needs its own login, a private network and an encrypted disk.
- **The backend serves plain HTTP.** A proxy or an ingress must add HTTPS, because Terraform sends the password with each request.
- **A run that crashes can leave its lock.** A person must check, then delete it with a request to the backend, because `terraform force-unlock` fails here.
- **The backend must run before the changes.** When it stops, the applications continue, but nobody can change the infrastructure with Terraform.

---

## When not to use it

- One person works alone on a test: the local file is enough.
- The team uses one cloud and asks no question about the states: the bucket of this cloud has fewer parts to run.
- The team also wants remote runs, approvals and policies: a complete platform does this, and this backend does not.
- Nobody in the company runs MongoDB, and nobody wants to learn it.

---

## What the lab covers

Step                  | What it shows
----------------------|----------------------------------------------------------------------
A state on one laptop | Bob tries to create a shop that already exists.
Start the backend     | Two containers start, and three people receive a login.
Move the state        | One command moves the state, and Bob finds the shop.
Two changes at once   | Bob waits, because Alice has the lock.
Query all the states  | One query finds the project with an old image.
Who can read a state  | Another team is refused, and the database shows why it needs a login.
Choose a backend      | The slides compare the alternatives, and give a first action.
