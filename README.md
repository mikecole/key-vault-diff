# key-vault-diff #
[![ci](https://github.com/mikecole/key-vault-diff/actions/workflows/ci.yml/badge.svg?branch=main)](https://github.com/mikecole/key-vault-diff/actions/workflows/ci.yml)
[![NuGet](https://img.shields.io/nuget/v/cole.key-vault-diff)](https://www.nuget.org/packages/cole.key-vault-diff)

This is a tool that will compare the entries in two different Azure Key Vaults and display the differences.

## To Install ##
`dotnet tool install --global cole.key-vault-diff`

Requires the .NET 10 runtime or later.

## To Use ##
### Comparing Secrets ###
`cole.key-vault-diff secret --source <keyvaultname1> --destination <keyvaultname2>`

Short forms: `-s` for `--source`, `-d` for `--destination`.

### Other Azure clouds ###
A vault name is looked up in public Azure (`<name>.vault.azure.net`). For other clouds or private endpoints, pass the vault's URI or host name instead:

`cole.key-vault-diff secret -s https://myvault.vault.usgovcloudapi.net/ -d myvault2.vault.usgovcloudapi.net`

Sign-in uses the matching authority for Azure Government (`*.vault.usgovcloudapi.net`) and Azure China (`*.vault.azure.cn`). For other clouds, set `AZURE_AUTHORITY_HOST`, or sign in to that cloud with the Azure CLI (`az cloud set`, then `az login`).

### Scripts and CI ###
`--no-prompt` prints the differences and exits without asking what to do. It is implied when input is redirected (for example in a CI job).

`cole.key-vault-diff secret -s <keyvaultname1> -d <keyvaultname2> --no-prompt`

The exit code says what was found, following the convention of `terraform plan -detailed-exitcode`:

| Exit code | Meaning |
|---|---|
| 0 | No differences (or nothing to compare) |
| 1 | Error, including invalid arguments |
| 2 | Differences found: a secret was added, deleted, modified, or is disabled and couldn't be compared |

After copying in interactive mode, the exit code reflects the last diff shown.

## Development ##
Code style is defined in `.editorconfig`. CI fails if `dotnet format` would change anything, so run it before pushing:

`dotnet format src/`

The tests need lowkey-vault running (`docker compose up -d`), and CI requires 100% line coverage.

### Releasing ###
Merging to `main` only builds and tests. To publish to NuGet, create a GitHub release with a tag like `v1.2.0`, and use **Generate release notes** for the changelog. The tag becomes the package version (semantic versioning). A tag with a suffix, such as `v1.3.0-beta.1`, publishes a prerelease.

## Support ##
Open a Github Issue.
