# key-vault-diff #
This is a tool that will compare the entries in two different Azure Key Vaults and display the differences.

## To Install ##
`dotnet tool install --global cole.key-vault-diff `

## To Use ##
### Comparing Secrets ###
`cole.key-vault-diff secret --source <keyvaultname1> --destination <keyvaultname2>`

Short forms: `-s` for `--source`, `-d` for `--destination`.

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

## Support ##
Open a Github Issue.
