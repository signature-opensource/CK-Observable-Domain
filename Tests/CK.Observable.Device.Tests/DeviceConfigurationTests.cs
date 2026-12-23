using CK.BinarySerialization;
using CK.Core;
using Shouldly;
using NUnit.Framework;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using static CK.Testing.MonitorTestHelper;
using CK.IO.DeviceModel;
using CK.IO.ObservableDevice;

namespace CK.Observable.Device.Tests;

[TestFixture]
public class DeviceConfigurationTests
{
    [Test]
    public async Task device_lifecycle_from_ObservableDevice_Async()
    {
        using var _ = TestHelper.Monitor.OpenInfo( nameof( device_lifecycle_from_ObservableDevice_Async ) );
        var host = new SampleDeviceHost();
        var sp = new SimpleServiceContainer();
        sp.Add( host );

        using var obs = new ObservableDomain( TestHelper.Monitor, nameof( device_lifecycle_from_ObservableDevice_Async ), false, serviceProvider: sp );

        var config = new SampleDeviceConfiguration()
        {
            Name = "n°1",
            Message = "Hello World!",
            PeriodMilliseconds = 5
        };

        OSampleDevice? device1 = null;
        await obs.ModifyThrowAsync( TestHelper.Monitor, () =>
        {
            device1 = new OSampleDevice( "n°1" );
            device1.LocalConfiguration.Value = config;
            device1.LocalConfiguration.SendDeviceConfigureCommand();
            // We have to wait for the event to be handled.
            device1.IsBoundDevice.ShouldBeFalse();
            device1.DeviceConfiguration.ShouldBeNull();
        } );
        Debug.Assert( device1 != null );
        await Task.Delay( 2000 );

        obs.Read( TestHelper.Monitor, () =>
        {
            device1.IsBoundDevice.ShouldBeTrue( "The ObservableDevice has created its Device!" );
            Debug.Assert( device1.DeviceConfiguration != null );
            device1.DeviceConfiguration.Message.ShouldBe( "Hello World!" );
            // The ObservableDevice.Configuration is a safe clone.
            device1.DeviceConfiguration.ShouldNotBeSameAs( config );
        } );

        // The local configuration reconfigures the device. The SampleDevice applies a reconfiguration when its period
        // changes (a message-only change is a DeviceReconfiguredResult.None: nothing changes). The ObservableDevice gets
        // the new configuration in a transaction of its sidekick (the device lifetime event): a fixed delay is exceeded
        // on a loaded machine.
        await obs.ModifyThrowAsync( TestHelper.Monitor, () =>
        {
            config.Message = "I've been reconfigured!";
            config.PeriodMilliseconds = 10;
            device1.LocalConfiguration.Value = config;
            device1.LocalConfiguration.SendDeviceConfigureCommand();
        } );
        await WaitForAsync( obs,
                            () => ((SampleDeviceConfiguration?)device1.DeviceConfiguration)?.Message == "I've been reconfigured!",
                            "The Device has been reconfigured." );

        obs.Read( TestHelper.Monitor, () =>
        {
            var c = (SampleDeviceConfiguration)device1.DeviceConfiguration!;
            c.PeriodMilliseconds.ShouldBe( 10 );
            // The ObservableDevice.Configuration is still a safe clone.
            c.ShouldNotBeSameAs( config );
        } );

        // By sending the destroy command from the domain, the Device is destroyed...
        await obs.ModifyThrowAsync( TestHelper.Monitor, () =>
        {
            device1.SendDestroyDeviceCommand();
        } );
        // ...and the ObservableDevice is unbound by a transaction of the sidekick (its device lifetime event): a fixed
        // delay is exceeded on a loaded machine.
        await WaitForAsync( obs, () => !device1.IsBoundDevice, "The Device has been destroyed." );

        obs.Read( TestHelper.Monitor, () =>
        {
            device1.IsBoundDevice.ShouldBeFalse( "The Device has been destroyed." );
            device1.DeviceConfiguration.ShouldBeNull();
        } );
    }

    // Waits until a condition read in the domain is true (the sidekicks update the domain in their own transactions).
    static async Task WaitForAsync( ObservableDomain obs, System.Func<bool> condition, string what )
    {
        var limit = System.DateTime.UtcNow.AddSeconds( 5 );
        while( !obs.Read( TestHelper.Monitor, condition ) )
        {
            if( System.DateTime.UtcNow > limit ) Assert.Fail( $"Timeout: {what}" );
            await Task.Delay( 5 );
        }
    }

    [SerializationVersion( 0 )]
    sealed class Root : ObservableRootObject
    {
        public readonly OSampleDeviceHost OHost;

        public Root()
        {
            OHost = new OSampleDeviceHost();
        }

        public Root( IBinaryDeserializer d, ITypeReadInfo info )
            : base( Sliced.Instance )
        {
            OHost = d.ReadObject<OSampleDeviceHost>();
        }

        public static void Write( IBinarySerializer s, in Root o )
        {
            s.WriteObject( o.OHost );
        }

    }

    [Test]
    public async Task ObservableDeviceHostObject_is_a_dashboard_with_device_and_ObservableDevice_Async()
    {
        using var _ = TestHelper.Monitor.OpenInfo( nameof( ObservableDeviceHostObject_is_a_dashboard_with_device_and_ObservableDevice_Async ) );
        var host = new SampleDeviceHost();
        var sp = new SimpleServiceContainer();
        sp.Add( host );
        var config = new SampleDeviceConfiguration()
        {
            Name = "n°1",
            Message = "Hello World!",
            PeriodMilliseconds = 5
        };
        await host.EnsureDeviceAsync( TestHelper.Monitor, config );

        using var obs = new ObservableDomain<Root>( TestHelper.Monitor, nameof( ObservableDeviceHostObject_is_a_dashboard_with_device_and_ObservableDevice_Async ), false, serviceProvider: sp );

        obs.Read( TestHelper.Monitor, () =>
        {
            obs.Root.OHost.Devices.ShouldBeEmpty( "Sidekick instantiation is deferred to the first transaction." );
        } );
        obs.HasWaitingSidekicks.ShouldBeTrue( "This indicates that at least one sidekick should be handled." );

        await obs.ModifyThrowAsync( TestHelper.Monitor, null );

        obs.Read( TestHelper.Monitor, () =>
        {
            obs.Root.OHost.Devices.ShouldNotBeEmpty( "Sidekick instantiation done." );
        } );

    }

    [TestCase( null, true )]
    [TestCase( DeviceControlAction.SafeReleaseControl, true )]
    [TestCase( DeviceControlAction.ReleaseControl, true )]
    [TestCase( DeviceControlAction.ForceReleaseControl, true )]

    [TestCase( DeviceControlAction.TakeControl, true )]
    [TestCase( DeviceControlAction.SafeTakeControl, true )]

    [TestCase( DeviceControlAction.TakeOwnership, true )]
    [Explicit( "TBD" )]
    public async Task config_from_Observable_Async( DeviceControlAction? initialConfiAction, bool clearDeviceHost )
    {
        var deviceHost = new SampleDeviceHost();
        var services = new SimpleServiceContainer();
        services.Add( deviceHost );

        using var memory = Util.RecyclableStreamManager.GetStream();
        var expectedControlStatus = ExpectedDeviceControlStatus( initialConfiAction );

        using( TestHelper.Monitor.OpenInfo( $"First run..." ) )
        {
            var obs = new ObservableDomain<Root>( TestHelper.Monitor, "Test", false, services );
            await obs.ModifyThrowAsync( TestHelper.Monitor, () =>
            {
                var oDevice = new OSampleDevice( "TheDevice" );
                obs.Root.OHost.Devices["TheDevice"].Object.ShouldBeSameAs( oDevice );
                oDevice.IsBoundDevice.ShouldBeFalse();
                oDevice.DeviceControlStatus.ShouldBe( DeviceControlStatus.MissingDevice );
                var c = oDevice.LocalConfiguration.Value;
                c.CheckValid( TestHelper.Monitor ).ShouldBeTrue( "An empty configuration is valid." );
                c.Status = DeviceConfigurationStatus.Runnable;
                c.PeriodMilliseconds = 3712;
                c.CheckValid( TestHelper.Monitor ).ShouldBeTrue();
                oDevice.LocalConfiguration.SendDeviceConfigureCommand( initialConfiAction );
            } );

            TestHelper.Monitor.Info( "Wait for the Device to appear in the ObservableDomain." );
            while( obs.Read( TestHelper.Monitor, () => obs.Root.OHost.Devices["TheDevice"].Status == DeviceControlStatus.MissingDevice ) )
                Thread.Sleep( 100 );

            TestHelper.Monitor.Info( "Checking status." );
            await obs.ModifyThrowAsync( TestHelper.Monitor, () =>
            {
                var oDevice = obs.Root.OHost.Devices["TheDevice"].Object;
                Debug.Assert( oDevice != null );
                oDevice.DeviceControlStatus.ShouldBe( expectedControlStatus );
                oDevice.LocalConfiguration.IsDirty.ShouldBeFalse();
            } );
            TestHelper.Monitor.Info( "Saving and disposing domain." );
            obs.Save( TestHelper.Monitor, memory );
            obs.Dispose( TestHelper.Monitor );
            TestHelper.Monitor.CloseGroup( $"Saved in {memory.Position} bytes." );
            memory.Position = 0;
        }

        if( clearDeviceHost )
        {
            TestHelper.Monitor.Info( "clearDeviceHost is true: destroying the device." );
            await deviceHost.ClearAsync( TestHelper.Monitor, waitForDeviceDestroyed: true );
        }
        using( TestHelper.Monitor.OpenInfo( $"Second run..." ) )
        {
            var obs = new ObservableDomain<Root>( TestHelper.Monitor, "Test", null, RewindableStream.FromStream( memory ), services );
            await obs.ModifyThrowAsync( TestHelper.Monitor, () =>
            {
                var oDevice = obs.Root.OHost.Devices["TheDevice"].Object;
                Debug.Assert( oDevice != null );
                oDevice.DeviceConfiguration.ShouldBeNull();
                oDevice.LocalConfiguration.ShouldNotBeNull();
                oDevice.DeviceControlStatus.ShouldBe( expectedControlStatus );
                //if( clearDeviceHost )
                //{
                //    oDevice.DeviceConfiguration.ShouldBeNull();
                //    oDevice.DeviceControlStatus.ShouldBe( DeviceControlStatus.MissingDevice );
                //}
                //else
                {
                    oDevice.DeviceConfiguration.ShouldNotBeNull();
                    oDevice.DeviceControlStatus.ShouldBe( expectedControlStatus );
                }
                oDevice.IsBoundDevice.ShouldBeTrue();
            } );
        }


        static DeviceControlStatus ExpectedDeviceControlStatus( DeviceControlAction? initialConfiAction ) => initialConfiAction switch
            {
                null or DeviceControlAction.SafeReleaseControl or DeviceControlAction.ReleaseControl or DeviceControlAction.ForceReleaseControl
                    => DeviceControlStatus.HasSharedControl,

                DeviceControlAction.SafeTakeControl or DeviceControlAction.TakeControl
                    => DeviceControlStatus.HasControl,

                DeviceControlAction.TakeOwnership
                    => DeviceControlStatus.HasOwnership,

                _ => Throw.NotSupportedException<DeviceControlStatus>()
            };

    }


}
