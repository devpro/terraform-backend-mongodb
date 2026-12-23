# Labs

Interactive labs of Terraform Backend MongoDB, written for [sidelab](https://github.com/devpro/sidelab).

Lab           | Covers
--------------|-----------------------------------------------------------------------------------------------------------------------------
[demo](demo/) | Why a team shares its Terraform state, how the backend works, a hands-on part with two users, the alternatives, how to start

## Shape of a lab

A lab is a folder of numbered steps, each with an `index.md` and a `step.yaml`, and a `lab.yaml` at its root with the title, the machine and the versions.
A fenced block marked ` ```bash exec ` renders a **Run** button, and the comment `verify` above it says what the block must print.
`shared/` holds the setup fragments, copied from the `computing-courses` repository, because sidelab refuses an include outside the repository.

`demo` runs Docker, Terraform, the backend and MongoDB on `docker`, a `runtime: vm` machine with a kernel of its own.
It installs the published image at `BACKEND_IMAGE`, not the working tree, so it shows what a user gets.
It needs no secret: the passwords are made at random in the lab.

## Keeping a lab working

The tasks use a sidelab checkout (`~/repos/sidelab`, or `SIDELAB_DIR`), with the Firecracker setup of its `docs/firecracker-setup.md` done.

Task                         | Effect
-----------------------------|--------------------------------------------------------------------------------------------
`task lab:lint`              | Checks the lab without a launcher
`task lab:verify`            | Runs every block against a disposable launcher, `STEPS=1-3` for a part of it
`task lab:record OUT=<file>` | Records the lab as a WebM, `<file>` an absolute path that ends in `.webm`
`task lab:stop`              | Stops a launcher left by `KEEP=1`, or by a run killed before its cleanup

A failed block is fixed on a kept run, which starts again from the position that the summary prints:

```bash
task lab:verify KEEP=1
task lab:verify KEEP=1 FROM=<step:line>
task lab:stop
```

## Changing a version

The versions are in `demo/lab.yaml`, each with the page it comes from.
`BACKEND_IMAGE`, `TFBEADM_URL` and `TFBEADM_SHA256` change together, because the script and the image come from the same commit.

## Video

[demo-video.md](demo-video.md) has the plan of the video, the text to say and the checks before the publication.
