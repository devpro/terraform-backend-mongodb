# A state on one laptop

Alice and Bob work in the same team, and they manage a small shop with Terraform.
Each of them has a terminal and a folder, as they would have a laptop.
Alice creates the shop, then Bob continues her work.

## Alice creates the shop

1. In the terminal of Alice, write the project.
   It has a random password for the database, an nginx image, and a container named `shop`:

   ```bash exec target=docker console=alice
   mkdir -p ~/lab/alice/shop && cd ~/lab/alice/shop
   tee main.tf <<EOT
   terraform {
     required_providers {
       docker = {
         source  = "kreuzwerker/docker"
         version = "${DOCKER_PROVIDER_VERSION}"
       }
       random = {
         source  = "hashicorp/random"
         version = "${RANDOM_PROVIDER_VERSION}"
       }
     }
   }

   resource "random_password" "database" {
     length  = 20
     special = false
   }

   resource "docker_image" "web" {
     name         = "nginx:${NGINX_OLD}"
     keep_locally = true
   }

   resource "docker_container" "shop" {
     name  = "shop"
     image = docker_image.web.image_id
     env   = ["DB_PASSWORD=\${random_password.database.result}"]
     ports {
       internal = 80
       external = 8081
     }
   }
   EOT
   ```

2. Download the two providers:

   <!-- verify: requires=network timeout=180 expect="Terraform has been successfully initialized" -->

   ```bash exec target=docker console=alice
   terraform init -input=false
   ```

3. Create the shop:

   <!-- verify: requires=network timeout=120 expect="Resources: 3 added" -->

   ```bash exec target=docker console=alice
   terraform apply -input=false -auto-approve
   ```

4. Look at the folder.
   Terraform wrote the file `terraform.tfstate`, its memory of what it created:

   <!-- verify: expect="terraform.tfstate" -->

   ```bash exec target=docker console=alice
   ls -l
   ```

5. Search for the password in this file.
   The state contains it in clear, so this file does not belong in Git:

   <!-- verify: -->

   ```bash exec target=docker console=alice
   grep '"result"' terraform.tfstate
   ```

## Bob continues the work

Bob receives the code from Git.
He does not receive the state, because it stayed on the laptop of Alice.

1. In the terminal of Bob, copy the code and download the providers:

   <!-- verify: requires=network timeout=180 expect="Terraform has been successfully initialized" -->

   ```bash exec target=docker console=bob
   mkdir -p ~/lab/bob/shop && cd ~/lab/bob/shop
   cp ~/lab/alice/shop/main.tf .
   terraform init -input=false
   ```

2. Ask Terraform what it would do.
   The shop is running, but Terraform wants to create the three resources again, because it has no memory of them:

   <!-- verify: requires=network timeout=120 expect="Plan: 3 to add" -->

   ```bash exec target=docker console=bob
   terraform plan -input=false
   ```

3. Bob applies the plan anyway.
   It fails, because a container named `shop` already exists.
   `|| true` lets the lab continue after this expected error:

   <!-- verify: requires=network timeout=120 expect="is already in use" -->

   ```bash exec target=docker console=bob
   terraform apply -input=false -auto-approve || true
   ```

> [!IMPORTANT]
> Here the name of the container stopped the mistake.
> A resource without a unique name, such as a virtual machine in a cloud, would exist twice, and the company would pay for both.
