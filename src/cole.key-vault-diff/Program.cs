using cole.key_vault_diff;
using DotMake.CommandLine;

Cli.Ext.ConfigureServices(ServiceRegistration.AddServices);

return await Cli.RunAsync<RootCommand>();
