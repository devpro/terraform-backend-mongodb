terraform {
  backend "http" {
    lock_method            = "POST"
    unlock_method          = "DELETE"
    skip_cert_verification = "true"
  }
}

variable "revision" {
  type    = number
  default = 1
}

# uses terraform_data so no provider credentials are needed, and its "any"-typed input stores the exact nested shape that no C# class models
locals {
  complex_payload = {
    metadata = {
      environment = "production"
      region      = "eu-west-3"
      revision    = var.revision
      tags        = ["billing:platform-eng", "critical", "pii=false"]
    }
    network = {
      cidr_blocks = ["10.0.0.0/16", "10.1.0.0/16"]
      subnets = [
        { name = "public-a", az = "eu-west-3a", public = true, capacity = 254 },
        { name = "private-a", az = "eu-west-3a", public = false, capacity = 65534 },
      ]
      enabled          = true
      disabled_feature = null
    }
    scaling = {
      min        = 1
      max        = 50
      target     = 12.5
      # exceeds Int64, so a real apply produces the large-integer shape rather than a hand-built payload
      identifier = 123456789012345678901234567890
    }
  }
}

resource "terraform_data" "complex_state" {
  input = local.complex_payload
}

resource "null_resource" "test_backend" {
  provisioner "local-exec" {
    command = "echo 'Testing HTTP backend state management'"
  }
}

resource "local_file" "test" {
  content  = "Test HTTP backend"
  filename = "${path.module}/temp.txt"
}

resource "random_string" "test" {
  length = 16
}
