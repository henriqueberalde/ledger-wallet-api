namespace Wallet.Api.IntegrationTests.Configuration;

[CollectionDefinition(Name, DisableParallelization = true)]
public class EnvironmentVariableCollection
{
    public const string Name = "ProcessEnvironmentVariables";
}
