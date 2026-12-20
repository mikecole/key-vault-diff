using DotMake.CommandLine;

namespace cole.key_vault_diff;

// Short forms only for options (-s, -d, -n), not for commands: no "s" alias for "secret".
[CliCommand(Description = "Compares the contents of two Azure Key Vaults.",
    ShortFormAutoGenerate = CliNameAutoGenerate.Options)]
public class RootCommand { }
