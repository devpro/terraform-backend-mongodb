#!/usr/bin/env bash
set -euo pipefail

# installs test tools without sudo into the job's temporary directory, leaving tools already on PATH unchanged

TOOLS_HOME="${RUNNER_TEMP:-$(mktemp -d)}"
mkdir -p "${TOOLS_HOME}/bin"
export PATH="${TOOLS_HOME}/bin:${PATH}"
if [[ -n "${GITHUB_PATH:-}" ]]; then
  echo "${TOOLS_HOME}/bin" >> "$GITHUB_PATH"
fi

if ! command -v terraform &> /dev/null; then
  echo "Install Terraform"
  terraform_version="1.17.3"
  # pins the checksum from HashiCorp's signed SHA256SUMS, because a checksum fetched from the same server proves nothing the download does not
  terraform_sha256="c020da3e2b9e6ab1484119034bfe4233aa2b1669fc10e2455edded020ccd0510"
  curl -fsSL --proto "=https" --tlsv1.2 -o "${TOOLS_HOME}/terraform.zip" "https://releases.hashicorp.com/terraform/${terraform_version}/terraform_${terraform_version}_linux_amd64.zip"
  echo "${terraform_sha256}  ${TOOLS_HOME}/terraform.zip" | sha256sum --check --strict
  # extracts with PowerShell, because the image has no unzip and pwsh is available on both kinds of runner
  pwsh -NoProfile -Command "Expand-Archive -Force -Path '${TOOLS_HOME}/terraform.zip' -DestinationPath '${TOOLS_HOME}/bin'"
  chmod +x "${TOOLS_HOME}/bin/terraform"
fi

if ! command -v htpasswd &> /dev/null; then
  echo "Install htpasswd"
  # stores apt state in a directory of the job, so apt-get runs without root
  apt_dir="${TOOLS_HOME}/apt"
  mkdir -p "${apt_dir}/lists/partial" "${apt_dir}/cache/archives/partial" "${apt_dir}/root"
  apt_options=(-o "Dir::State::Lists=${apt_dir}/lists" -o "Dir::Cache=${apt_dir}/cache" -o "Dir::Cache::Archives=${apt_dir}/cache/archives" -o Debug::NoLocking=1 -o "APT::Sandbox::User=$(id -un)")
  apt-get "${apt_options[@]}" update > /dev/null
  (cd "${apt_dir}" && apt-get "${apt_options[@]}" download apache2-utils libapr1t64 libaprutil1t64 > /dev/null)
  for package in "${apt_dir}"/*.deb; do dpkg-deb -x "$package" "${apt_dir}/root"; done
  printf '#!/usr/bin/env bash\nLD_LIBRARY_PATH="%s/usr/lib/x86_64-linux-gnu" exec "%s/usr/bin/htpasswd" "$@"\n' "${apt_dir}/root" "${apt_dir}/root" > "${TOOLS_HOME}/bin/htpasswd"
  chmod +x "${TOOLS_HOME}/bin/htpasswd"
fi
