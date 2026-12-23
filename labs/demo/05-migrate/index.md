# Move the state

Terraform knows how to move a state from one place to another.
Nobody creates the shop again, and nothing stops.

## Alice moves the state

1. Tell Terraform to use the `http` backend, in a new file of the project.
   This file has no address and no password, so it can go to Git:

   ```bash exec target=docker console=alice
   cd ~/lab/alice/shop
   tee backend.tf <<EOT
   terraform {
     backend "http" {
       lock_method   = "POST"
       unlock_method = "DELETE"
     }
   }
   EOT
   ```

2. Write the address and the login of Alice in a file outside the project.
   In the address, `web` is the team and `shop` is the name of the state:

   ```bash exec target=docker console=alice
   tee ~/lab/alice/shop.env <<'EOT'
   export TF_HTTP_ADDRESS=http://127.0.0.1:9001/web/state/shop
   export TF_HTTP_LOCK_ADDRESS=$TF_HTTP_ADDRESS/lock
   export TF_HTTP_UNLOCK_ADDRESS=$TF_HTTP_ADDRESS/lock
   export TF_HTTP_USERNAME=alice
   export TF_HTTP_PASSWORD=$(cat ~/lab/secrets/alice.txt)
   EOT
   source ~/lab/alice/shop.env
   ```

3. Move the state.
   `-migrate-state` copies the local file to the new backend, and `-force-copy` answers `yes` to the question:

   <!-- verify: requires=network timeout=120 expect="Successfully configured the backend" -->

   ```bash exec target=docker console=alice
   terraform init -migrate-state -force-copy
   ```

4. Check that Terraform still knows the shop.
   There is nothing to change:

   <!-- verify: requires=network timeout=120 expect="No changes." -->

   ```bash exec target=docker console=alice
   terraform plan -input=false
   ```

5. Delete the old files, which contain the password:

   ```bash exec target=docker console=alice
   rm -f terraform.tfstate terraform.tfstate.backup && ls
   ```

## Bob uses the same state

1. In the terminal of Bob, delete the useless state of the last step, then copy the code and the settings.
   Bob uses his own login:

   ```bash exec target=docker console=bob
   cd ~/lab/bob/shop && rm -f terraform.tfstate*
   cp ~/lab/alice/shop/backend.tf .
   sed 's/alice/bob/' ~/lab/alice/shop.env > ~/lab/bob/shop.env
   source ~/lab/bob/shop.env
   ```

2. Connect to the backend:

   <!-- verify: requires=network timeout=120 expect="Successfully configured the backend" -->

   ```bash exec target=docker console=bob
   terraform init -input=false
   ```

3. Ask for the plan again.
   Terraform wanted to create three resources before, and now it finds the shop:

   <!-- verify: requires=network timeout=120 expect="No changes." -->

   ```bash exec target=docker console=bob
   terraform plan -input=false
   ```

> [!TIP]
> The move took one file, five variables and one command.
> It works the same way from a bucket, or back to a file.
