# Query all the states

A team has many projects, and each one has its state.
With files, a question about all of them needs a script that downloads and reads each file.
Here each state is a document, so one query is enough.

## A second project

1. Write a small blog, with the old version of nginx:

   ```bash exec target=docker console=alice
   mkdir -p ~/lab/alice/blog && cd ~/lab/alice/blog
   cp ../shop/backend.tf .
   tee main.tf <<EOT
   terraform {
     required_providers {
       docker = {
         source  = "kreuzwerker/docker"
         version = "${DOCKER_PROVIDER_VERSION}"
       }
     }
   }

   resource "docker_image" "web" {
     name         = "nginx:${NGINX_OLD}"
     keep_locally = true
   }

   resource "docker_container" "blog" {
     name  = "blog"
     image = docker_image.web.image_id
     ports {
       internal = 80
       external = 8082
     }
   }
   EOT
   ```

2. Give this project its own state.
   Only the last word of the address changes, and the backend needs no preparation:

   ```bash exec target=docker console=alice
   sed 's/shop$/blog/' ~/lab/alice/shop.env > ~/lab/alice/blog.env
   source ~/lab/alice/blog.env && echo ${TF_HTTP_ADDRESS}
   ```

3. Create the blog:

   <!-- verify: requires=network timeout=180 expect="Resources: 2 added" -->

   ```bash exec target=docker console=alice
   terraform init -input=false && terraform apply -input=false -auto-approve
   ```

## One question, all the projects

1. List the states of the team, with the version of Terraform that wrote each one and the number of its resources:

   <!-- verify: timeout=30 expect="name: 'blog'" -->

   ```bash exec target=docker console=alice
   docker exec mongodb mongosh --quiet tfbackend --eval '
     db.tf_state.aggregate([
       { $project: { _id: 0, tenant: 1, name: 1,
           terraform: "$value.terraform_version",
           resources: { $size: "$value.resources" } } }
     ])'
   ```

2. A security notice asks to leave nginx 1.30.
   Find the projects that still use it:

   <!-- verify: timeout=30 expect="project: 'blog'" -->

   ```bash exec target=docker console=alice
   docker exec mongodb mongosh --quiet tfbackend --eval '
     db.tf_state.aggregate([
       { $unwind: "$value.resources" },
       { $match: { "value.resources.type": "docker_image" } },
       { $unwind: "$value.resources.instances" },
       { $project: { _id: 0, project: "$name",
           image: "$value.resources.instances.attributes.name" } },
       { $match: { image: /nginx:1\.30/ } }
     ])'
   ```

The answer is `blog`, and the shop is not in the list because Alice upgraded it.
Nobody opened a file, and nobody ran Terraform.

> [!NOTE]
> Other applications can do the same.
> Liveship, another application of the same author, reads this collection to show the states next to the clusters.
