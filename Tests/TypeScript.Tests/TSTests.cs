using NUnit.Framework;
using Shouldly;
using System.IO;
using System.Threading.Tasks;
using CK.Testing;
using CK.Setup;
using static CK.Testing.MonitorTestHelper;

namespace CK.TS.ObservableDomain.Tests;

[TestFixture]
public class TSTests
{
    [Test]
    public async Task CK_TS_ObservableDomain_Async()
    {
        var targetProjectPath = TestHelper.GetTypeScriptInlineTargetProjectPath();

        EngineConfiguration configuration = TestHelper.CreateDefaultEngineConfiguration();
        configuration.FirstBinPath.EnsureTypeScriptConfigurationAspect( targetProjectPath );
        configuration.FirstBinPath.Assemblies.Add( "CK.TS.ObservableDomain" );
        await configuration.RunSuccessfullyAsync();

        await using var runner = TestHelper.CreateTypeScriptRunner( targetProjectPath );
        runner.Run();
    }

    [Test]
    public async Task CK_TS_ObservableDomain_DualCasing_Async()
    {
        var targetProjectPath = TestHelper.GetTypeScriptInlineTargetProjectPath();

        EngineConfiguration configuration = TestHelper.CreateDefaultEngineConfiguration();
        configuration.FirstBinPath.EnsureTypeScriptConfigurationAspect( targetProjectPath );
        configuration.FirstBinPath.Assemblies.Add( "CK.TS.ObservableDomain" );
        configuration.FirstBinPath.Assemblies.Add( "CK.TS.ObservableDomain.DualCasing" );
        await configuration.RunSuccessfullyAsync();

        await using var runner = TestHelper.CreateTypeScriptRunner( targetProjectPath );
        runner.Run();
    }

    // The package generates a command, its connection sends it: it brings the TypeScript of the Cris commands (no assembly
    // that has the generator is registered here).
    [Test]
    public async Task the_SignalR_watcher_package_brings_the_Cris_commands_Async()
    {
        var targetProjectPath = TestHelper.CleanupFolder( TestHelper.GetTypeScriptGeneratedOnlyTargetProjectPath(), false );
        var configuration = TestHelper.CreateDefaultEngineConfiguration();
        configuration.FirstBinPath.Path = TestHelper.BinFolder;
        configuration.FirstBinPath.EnsureTypeScriptConfigurationAspect( targetProjectPath ).EnsureCrisFrontier();
        configuration.FirstBinPath.Types.Add( typeof( CK.Observable.SignalRWatcher.ObservableSignalRPackage ), typeof( CK.TypeScript.TypeScriptClientFeature ) );
        configuration.FirstBinPath.Assemblies.Add( "CK.TS.ObservableDomain" );
        await configuration.RunSuccessfullyAsync();
        File.Exists( targetProjectPath.Combine( "ck-gen/CK/Cris/CrisEndpoint.ts" ) ).ShouldBeTrue();
    }

    [Test]
    public async Task CK_Observable_SignalRWatcher_Async()
    {
        var targetProjectPath = TestHelper.GetTypeScriptInlineTargetProjectPath();

        var configuration = TestHelper.CreateDefaultEngineConfiguration();
        // The App serves "/.cris" (CK.Cris.AspNet): the client has a frontier.
        configuration.FirstBinPath.EnsureTypeScriptConfigurationAspect( targetProjectPath ).EnsureCrisFrontier();
        configuration.FirstBinPath.Assemblies.Add( "CK.Observable.SignalRWatcher" );
        configuration.FirstBinPath.Assemblies.Add( "CK.Cris.AspNet" );
        await configuration.RunSuccessfullyAsync();

        await using var runner = TestHelper.CreateTypeScriptRunner( targetProjectPath );
        runner.Run();
    }

}
