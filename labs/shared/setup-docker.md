## The machine

Docker needs a Linux kernel and administrator rights.
The lab container has neither, so this lab also starts a virtual machine (`runtime: vm` in `lab.yaml`).
The machine runs Debian 12 with its own kernel, and its user is `root`.
The terminal of this lab is connected to this machine.

1. Check the system and the user:

   <!-- verify: expect="Debian GNU/Linux 12" -->

   ```bash exec target=docker
   . /etc/os-release && echo "${PRETTY_NAME}" && uname -r && id -un
   ```

## Versions

The versions and the URLs of this lab are variables, declared under `env:` in `lab.yaml`.
To use another version or another mirror, change the variable.

1. Check that the variables are available in the terminal:

   <!-- verify: expect="Docker 5:29" -->

   ```bash exec target=docker
   echo "Docker ${DOCKER_VERSION}"
   ```

## Docker's apt repository

Docker signs its packages with a key.
Before the installation, download this key and compare its fingerprint with the one in the documentation.

1. Install `iptables`, which Docker uses to publish ports.
   `DEBIAN_FRONTEND=noninteractive` tells `apt-get` not to ask questions:

   <!-- verify: requires=network timeout=180 -->

   ```bash exec target=docker
   export DEBIAN_FRONTEND=noninteractive && \
   apt-get update -qq && \
   apt-get install -y -qq iptables > /dev/null 2>&1
   ```

2. Download the key and check its fingerprint.
   The command prints the fingerprint if it is correct, and it fails if it is not:

   <!-- verify: requires=network timeout=60 expect="9DC8 5822 9FC7 DD38" -->

   ```bash exec target=docker
   install -m 0755 -d /etc/apt/keyrings && \
   wget -q "${DOCKER_APT_URL}/gpg" -O /etc/apt/keyrings/docker.asc && \
   chmod a+r /etc/apt/keyrings/docker.asc && \
   gpg --show-keys --with-colons /etc/apt/keyrings/docker.asc 2> /dev/null | grep -q "fpr:::::::::${DOCKER_GPG_FINGERPRINT}:" && \
   gpg --show-keys --fingerprint /etc/apt/keyrings/docker.asc
   ```

3. Add the Docker repository to `apt`, for the Debian release and the processor of this machine:

   <!-- verify: requires=network timeout=120 expect="Suites: bookworm" -->

   ```bash exec target=docker
   tee /etc/apt/sources.list.d/docker.sources <<EOT
   Types: deb
   URIs: ${DOCKER_APT_URL}
   Suites: $(. /etc/os-release && echo "$VERSION_CODENAME")
   Components: stable
   Architectures: $(dpkg --print-architecture)
   Signed-By: /etc/apt/keyrings/docker.asc
   EOT
   apt-get update -qq
   ```

## Docker Engine

1. Install Docker Engine, the `docker` command, the container runtime `containerd`, and the Buildx and Compose plugins:

   <!-- verify: requires=network timeout=300 expect="Docker version 29." -->

   ```bash exec target=docker
   export DEBIAN_FRONTEND=noninteractive && \
   apt-get install -y -qq docker-ce="${DOCKER_VERSION}" docker-ce-cli="${DOCKER_VERSION}" containerd.io docker-buildx-plugin docker-compose-plugin > /dev/null 2>&1 ; \
   docker --version
   ```

2. Start the Docker daemon in the background.
   This machine has no systemd, so nothing starts the daemon automatically.
   `setsid` keeps the daemon running when the terminal closes.
   `ulimit` allows the containers to open more files, because some databases need it:

   ```bash exec target=docker
   ulimit -n 65535
   setsid nohup dockerd > /var/log/dockerd.log 2>&1 &
   ```

   Wait until the daemon answers, then print its version:

   <!-- verify: expect="Server Version: 29." -->

   ```bash exec target=docker
   for i in $(seq 1 30); do docker info > /dev/null 2>&1 && break; sleep 1; done; \
   docker info | grep -E "Server Version|Storage Driver|Cgroup Version"
   ```

   Check the limit of open files:

   <!-- verify: expect="open files of the daemon: 65535" -->

   ```bash exec target=docker
   echo "open files of the daemon: $(awk '/open files/ {print $4}' "/proc/$(pgrep -x dockerd)/limits")"
   ```

   > [!NOTE]
   > On a machine with systemd, the package starts the daemon, and `systemctl status docker` shows its state.

3. Test the installation with the image `hello-world`.
   Docker downloads the image from Docker Hub, then runs it:

   <!-- verify: requires=network timeout=120 expect="Hello from Docker!" -->

   ```bash exec target=docker
   docker run --rm hello-world
   ```

> [!NOTE]
> The editor of the lab cannot open the files of this machine.
> The commands of this course create the files and show their content.
