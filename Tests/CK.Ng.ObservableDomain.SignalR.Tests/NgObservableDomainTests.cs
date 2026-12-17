using CK.Core;
using CK.Testing;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Hosting;
using NUnit.Framework;
using System.Threading.Tasks;
using static CK.Testing.MonitorTestHelper;

namespace CK.Ng.ObservableDomain.Tests;

[TestFixture]
public class NgObservableDomainTests
{
    [Test]
    public async Task CK_Ng_Observable_Domain_SignalR_Async()
    {
        var targetProjectPath = TestHelper.GetTypeScriptInlineTargetProjectPath();

        var configuration = TestHelper.CreateDefaultEngineConfiguration();
        configuration.FirstBinPath.Path = TestHelper.BinFolder;
        // A party: the "HttpEndpoint" feature serves the endpoint.
        configuration.FirstBinPath.Assemblies.Add( AspNetServerTestHelperExtensions.HttpEndpointAssembly );
        configuration.FirstBinPath.Assemblies.AddRange( ["CK.Ng.ObservableDomain.SignalR", "CK.Ng.Cris.AspNet"] );
        configuration.FirstBinPath.Types.Add( typeof( NgODTestPackage ) );

        var tsConfig = configuration.FirstBinPath.EnsureTypeScriptConfigurationAspect( targetProjectPath ).EnsureCrisFrontier();

        var map = (await configuration.RunSuccessfullyAsync()).LoadMap();
        await using var server = await map.CreateRunningAspNetServerAsync();
        await using var runner = TestHelper.CreateTypeScriptRunner( targetProjectPath, server.ServerAddress );
        await TestHelper.SuspendAsync( resume => resume );
        runner.Run();
    }
}
