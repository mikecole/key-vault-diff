# key-vault-diff #
This is a tool that will compare the entries in two different Azure Key Vaults and display the differences.

## To Install ##
`dotnet tool install --global cole.key-vault-diff `

## To Use ##
### Comparing Secrets ###
`cole.key-vault-diff secret --source <keyvaultname1> --destination <keyvaultname2>`

Short forms: `-s` for `--source`, `-d` for `--destination`.

## Support ##
Open a Github Issue.
