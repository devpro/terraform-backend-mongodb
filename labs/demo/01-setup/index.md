# Setup

This lab has its own virtual machine.
The setup installs Docker Engine, Terraform and two small tools in it, then it downloads the images.

> [!NOTE]
> These steps are shown on purpose, so nothing is done by "magic" and this lab can be reproduced in any environment.

<!-- include: ../../shared/setup-docker.md -->

## The images

Docker downloads the images in the background, while the next parts install the tools.

1. Start the downloads: MongoDB, the backend, and two versions of nginx.

   ```bash exec target=docker
   echo mongo:${MONGODB_VERSION} ${BACKEND_IMAGE} nginx:${NGINX_OLD} nginx:${NGINX_NEW} \
     | nohup xargs -n 1 -P 4 docker pull -q > /var/log/pull.log 2>&1 &
   ```

<!-- include: ../../shared/setup-terraform-machine.md -->

## The administration script

The project has a script named `tfbeadm`, which creates the indexes and the users in MongoDB.
It needs `htpasswd` to hash the passwords.

1. Install `htpasswd` and `curl`:

   <!-- verify: requires=network timeout=180 expect="/usr/bin/htpasswd" -->

   ```bash exec target=docker
   DEBIAN_FRONTEND=noninteractive apt-get install -y -qq apache2-utils curl > /dev/null 2>&1
   command -v htpasswd curl
   ```

2. Download the script, and compare it with its checksum:

   <!-- verify: requires=network timeout=60 expect="tfbeadm: OK" -->

   ```bash exec target=docker
   cd /usr/local/bin && wget -q "${TFBEADM_URL}" -O tfbeadm && \
   echo "${TFBEADM_SHA256}  tfbeadm" | sha256sum --check && \
   chmod +x tfbeadm
   ```

3. Wait until Docker has the four images:

   <!-- verify: requires=network timeout=320 -->

   ```bash exec target=docker
   timeout 300 bash -c 'until docker image inspect mongo:${MONGODB_VERSION} ${BACKEND_IMAGE} nginx:${NGINX_OLD} nginx:${NGINX_NEW} > /dev/null 2>&1; do sleep 2; done'
   ```
