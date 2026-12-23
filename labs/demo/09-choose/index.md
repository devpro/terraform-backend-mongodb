# Choose a backend

The lab used one backend.
This step compares it with the others, and it ends with a first action.
The numbers date from 23 December 2026.

---

## Start from the need of the team

![Four questions in order: a team that wants remote runs and policies takes a platform; a team whose programs query all the states takes Terraform Backend MongoDB or KiloLock, depending on its database; a team with its code in GitLab uses GitLab; a team on one cloud uses the bucket of this cloud; any other team uses the pg or kubernetes backend](../assets/decide-dark.svg#gh-dark-mode-only)
![Four questions in order: a team that wants remote runs and policies takes a platform; a team whose programs query all the states takes Terraform Backend MongoDB or KiloLock, depending on its database; a team with its code in GitLab uses GitLab; a team on one cloud uses the bucket of this cloud; any other team uses the pg or kubernetes backend](../assets/decide.svg#gh-light-mode-only)

---

## Three families

Family                          | What the team runs                       | Examples
--------------------------------|------------------------------------------|------------------------------------------------------------
A backend built into Terraform  | A bucket, a database or a cluster        | `s3`, `azurerm`, `gcs`, `pg`, `kubernetes`
A server for the `http` backend | A server, and often a database           | This project, GitLab, Lynx, terraform-backend-git, KiloLock
A platform                      | Nothing with a hosted one, or many parts | HCP Terraform, Terrakube, OTF

> [Terraboard](https://github.com/camptocamp/terraboard) and [Atlantis](https://github.com/runatlantis/atlantis) are not in this list.
> The first shows states and the second runs Terraform from pull requests, but neither of them is a backend.

---

## Built into Terraform: for and against

Backend                                                                               | For                                                                                                                                        | Against
--------------------------------------------------------------------------------------|--------------------------------------------------------------------------------------------------------------------------------------------|---------------------------------------------------------------------------
[`s3`](https://developer.hashicorp.com/terraform/language/backend/s3)                 | The bucket keeps old versions, and it locks without DynamoDB since [1.11](https://github.com/hashicorp/terraform/blob/v1.11/CHANGELOG.md). | The lock is off by default, and a state is a closed file.
[`azurerm`](https://developer.hashicorp.com/terraform/language/backend/azurerm)       | The lock is always active, and Azure manages the storage.                                                                                  | A state is a closed file.
[`gcs`](https://developer.hashicorp.com/terraform/language/backend/gcs)               | The backend locks, and the bucket can keep old versions.                                                                                   | A state is a closed file.
[`pg`](https://developer.hashicorp.com/terraform/language/backend/pg)                 | A PostgreSQL database is enough, without another server.                                                                                   | The state is in a text column, and each user needs access to the database.
[`kubernetes`](https://developer.hashicorp.com/terraform/language/backend/kubernetes) | A cluster is enough, and the state is a Secret.                                                                                            | The state depends on the cluster.

---

## Servers for the http backend

Server                                                                           | Licence    | The state is in
---------------------------------------------------------------------------------|------------|------------------------
[Terraform Backend MongoDB](https://github.com/devpro/terraform-backend-mongodb) | AGPL 3.0   | MongoDB
[Lynx](https://github.com/Clivern/Lynx)                                          | MIT        | PostgreSQL
[terraform-backend-git](https://github.com/plumber-cd/terraform-backend-git)     | Apache 2.0 | A Git repository
[nimbolus/terraform-backend](https://github.com/nimbolus/terraform-backend)      | BSD 3      | Files, S3 or PostgreSQL
[KiloLock](https://github.com/kilolockio/kilolock)                               | Apache 2.0 | PostgreSQL

These are community projects.
Before a choice, the date of the last change and the answers to the issues are worth a look.

---

## Servers: for and against

Server                     | For                                                                     | Against
---------------------------|-------------------------------------------------------------------------|------------------------------------------------------------------
Terraform Backend MongoDB  | The state is a document that programs query, with a history of changes. | It has no web interface and no command to restore an old version.
Lynx                       | It has a web interface, snapshots and a way back to an old state.       | It needs PostgreSQL.
terraform-backend-git      | Git keeps each version, and there is no database.                       | The states are in a repository, so its readers can see them.
nimbolus/terraform-backend | It encrypts the states, with Vault if needed.                           | Its page says that it is in an early state.
KiloLock                   | It has a queryable history in PostgreSQL.                               | Its page says that a part of it is experimental.

---

## GitLab and the platforms

Product                                                                        | Cost                                                                               | For                                                     | Against
-------------------------------------------------------------------------------|------------------------------------------------------------------------------------|---------------------------------------------------------|---------------------------------------------------------------------
[GitLab](https://docs.gitlab.com/user/infrastructure/iac/terraform_state/)     | It is in the free tier.                                                            | It encrypts the states and keeps their versions.        | The states belong to GitLab projects.
[HCP Terraform](https://developer.hashicorp.com/terraform/cloud-docs/overview) | It is free up to 500 resources, then the price depends on the number of resources. | It has runs, policies and a registry, without a server. | The states are at a vendor, and the free plan has one run at a time.
[Terrakube](https://github.com/terrakube-io/terrakube)                         | It is free (Apache 2.0).                                                           | It has runs and a web interface.                        | It needs a database, Redis and an object storage.
[OTF](https://github.com/leg100/otf)                                           | It is free (MPL 2.0).                                                              | It has runs, teams and single sign-on.                  | It needs a server and PostgreSQL.

---

## The strengths of this backend

- **The states answer questions.** One query reads all the projects, without a download and without Terraform.
- **It uses what exists.** Terraform and OpenTofu speak to it without a plugin, and MongoDB brings the replication and the tools that its team already knows.
- **It works in any place.** The same container runs on a laptop, in a private network and in any cloud.
- **The teams are separate.** A login belongs to one tenant, and the backend refuses it for five minutes after ten wrong passwords.
- **It is easy to leave.** `terraform init -migrate-state` moves a state to another backend.

---

## Good to know before the start

Today                                    | What to do
-----------------------------------------|-------------------------------------------------------------------------
The history shows what changed and when. | A backup of MongoDB brings an old version back.
The history keeps every change.          | An administrator deletes the old entries.
A run that crashes can leave its lock.   | One request deletes it, as the summary shows.
The licence is AGPL 3.0.                 | A company that offers a changed version as a service shares its changes.

> The project is open source, so an issue or a pull request can change this table.

---

## Which one to try first

Situation                                        | First choice to try        | Because
-------------------------------------------------|----------------------------|--------------------------------------------------------
A team on one cloud                              | The bucket of the cloud    | There is no server to run.
A team with its code and its pipelines in GitLab | GitLab                     | The login and the versions are already there.
A team that runs MongoDB, or that queries states | Terraform Backend MongoDB  | The database is there, and the states become data.
A team that wants approvals and policies         | HCP Terraform or Terrakube | A backend only stores the states.
A person who learns Terraform                    | The local file             | A shared state answers a problem that is not there yet.

---

## This week

No new tool is necessary for the first check.

1. List the projects, and write where the state of each one is.
2. Search for states in Git, because they contain passwords:

   ```bash
   git log --all --oneline -- '*.tfstate'
   ```

3. Check that each shared backend has an active lock.
   For `s3`, the option is `use_lockfile`.
4. Write one question about all the projects, and count the minutes that its answer needs.
