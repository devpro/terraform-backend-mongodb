## Terraform

[Terraform](https://developer.hashicorp.com/terraform) is HashiCorp's tool for infrastructure as code, a single binary.
The setup installs Terraform from its release archive, and checks the archive twice.
First, the setup checks the signature that HashiCorp made of the list of checksums, with the key whose fingerprint HashiCorp publishes on its security page.
Then, the setup compares the archive with this list of checksums.

1. Download the signing key, and compare its fingerprint with the one of the security page.
   The command fails when they differ, and prints the fingerprint when they match:

   <!-- verify: requires=network timeout=60 expect="72D7 468F" -->

   ```bash exec target=docker
   mkdir -p ~/lab/terraform-download && cd ~/lab/terraform-download && \
   wget -q https://www.hashicorp.com/.well-known/pgp-key.txt && \
   gpg --show-keys --with-colons pgp-key.txt 2> /dev/null | grep -q "fpr:::::::::${HASHICORP_GPG_FINGERPRINT}:" && \
   gpg --show-keys --fingerprint pgp-key.txt 2> /dev/null | head -2 && \
   gpg --import pgp-key.txt 2> /dev/null
   ```

2. Download the archive, the checksums and their signature, and verify the signature:

   <!-- verify: requires=network timeout=180 expect="Good signature from" -->

   ```bash exec target=docker
   cd ~/lab/terraform-download && \
   wget -q "https://releases.hashicorp.com/terraform/${TERRAFORM_VERSION}/terraform_${TERRAFORM_VERSION}_linux_amd64.zip" \
     "https://releases.hashicorp.com/terraform/${TERRAFORM_VERSION}/terraform_${TERRAFORM_VERSION}_SHA256SUMS" \
     "https://releases.hashicorp.com/terraform/${TERRAFORM_VERSION}/terraform_${TERRAFORM_VERSION}_SHA256SUMS.sig" && \
   gpg --verify "terraform_${TERRAFORM_VERSION}_SHA256SUMS.sig" "terraform_${TERRAFORM_VERSION}_SHA256SUMS"
   ```

   `gpg` warns that the key is not certified, which is expected: the previous step already compared the fingerprint with the page of HashiCorp.

3. Check the archive against the signed checksums, install the binary for every user of the machine, and check the version:

   <!-- verify: expect="Terraform v1." -->

   ```bash exec target=docker
   cd ~/lab/terraform-download && \
   sha256sum --check --ignore-missing "terraform_${TERRAFORM_VERSION}_SHA256SUMS" && \
   python3 -m zipfile -e "terraform_${TERRAFORM_VERSION}_linux_amd64.zip" unpacked && \
   install -m 0755 unpacked/terraform /usr/local/bin/terraform && \
   cd ~/lab && rm -rf ~/lab/terraform-download && \
   terraform version
   ```
