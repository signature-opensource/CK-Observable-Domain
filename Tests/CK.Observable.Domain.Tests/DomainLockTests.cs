using CK.BinarySerialization;
using CK.Core;
using NUnit.Framework;
using Shouldly;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

using static CK.Testing.MonitorTestHelper;

namespace CK.Observable.Domain.Tests;

/// <summary>
/// An exception during a transaction must leave the domain usable: the next transaction, from another command,
/// must get the domain's lock.
/// <para>
/// These tests do not dispose the domain with a using: when the lock stays held, Dispose waits forever.
/// </para>
/// </summary>
[TestFixture]
public class DomainLockTests
{
    /// <summary>An object with an exported computed property whose getter throws on demand.</summary>
    [SerializationVersion( 0 )]
    public sealed class OFragile : ObservableObject
    {
        public static bool GetterThrows;

        public OFragile()
        {
        }

        OFragile( IBinaryDeserializer d, ITypeReadInfo info )
            : base( Sliced.Instance )
        {
        }

        public static void Write( IBinarySerializer s, in OFragile o )
        {
        }

        /// <summary>Computed and exported: the exported properties of a new object are read when its transaction commits.</summary>
        public int Computed => GetterThrows ? throw new InvalidOperationException( "The getter throws." ) : 42;
    }

    /// <summary>A client that can roll back a failed transaction from its memory snapshot.</summary>
    class RollbackClient : MemoryTransactionProviderClient
    {
        readonly string _domainName;

        public RollbackClient( string domainName ) => _domainName = domainName;

        protected override ObservableDomain DeserializeDomain( IActivityMonitor monitor, RewindableStream stream, bool? startTimer )
            => new ObservableDomain( monitor, _domainName, this, stream, startTimer: startTimer );
    }

    /// <summary>A client whose transaction start throws on demand.</summary>
    sealed class StartFailingClient : RollbackClient
    {
        public StartFailingClient( string domainName ) : base( domainName ) { }

        public bool Fail;

        public override void OnTransactionStart( IActivityMonitor monitor, ObservableDomain d, DateTime timeUtc )
        {
            if( Fail ) throw new InvalidOperationException( "The transaction start throws." );
            base.OnTransactionStart( monitor, d, timeUtc );
        }
    }

    /// <summary>A client that swallows the exceptions of the transaction code.</summary>
    sealed class SwallowingClient : RollbackClient
    {
        public SwallowingClient( string domainName ) : base( domainName ) { }

        public override void OnUnhandledException( IActivityMonitor monitor, ObservableDomain d, Exception ex, ref bool swallowError )
        {
            monitor.Info( "The exception is swallowed (test).", ex );
            swallowError = true;
        }
    }

    [TearDown]
    public void Reset() => OFragile.GetterThrows = false;

    /// <summary>Another command: another thread, with a timeout so that a held lock fails the test instead of hanging it.</summary>
    static Task<TransactionResult> NextTransactionAsync( ObservableDomain d )
        => Task.Run( () => d.TryModifyAsync( TestHelper.Monitor, () => { }, millisecondsTimeout: 2000 ) );

    [Test]
    public async Task a_getter_that_throws_on_a_new_object_fails_the_transaction_and_releases_the_lock_Async()
    {
        const string name = nameof( a_getter_that_throws_on_a_new_object_fails_the_transaction_and_releases_the_lock_Async );
        var d = new ObservableDomain( TestHelper.Monitor, name, startTimer: false, client: new RollbackClient( name ) );

        OFragile.GetterThrows = true;
        var first = await d.TryModifyAsync( TestHelper.Monitor, () => new OFragile() );
        OFragile.GetterThrows = false;

        first.Success.ShouldBeFalse( "the getter error is a transaction error." );
        first.Errors.ShouldNotBeEmpty();
        d.Read( TestHelper.Monitor, () => d.AllObjects.Items.OfType<OFragile>().ShouldBeEmpty( "the transaction is rolled back." ) );

        var next = await NextTransactionAsync( d );
        next.IsStartTimeoutError.ShouldBeFalse( "the lock is released after the failed transaction." );
        next.Success.ShouldBeTrue();
        d.Dispose();
    }

    [Test]
    public async Task a_client_whose_transaction_start_throws_leaves_the_domain_usable_Async()
    {
        const string name = nameof( a_client_whose_transaction_start_throws_leaves_the_domain_usable_Async );
        var client = new StartFailingClient( name );
        var d = new ObservableDomain( TestHelper.Monitor, name, startTimer: false, client: client );

        client.Fail = true;
        var first = await d.TryModifyAsync( TestHelper.Monitor, () => { } );
        first.Success.ShouldBeFalse( "the client refused the transaction." );
        client.Fail = false;

        var next = await NextTransactionAsync( d );
        next.IsStartTimeoutError.ShouldBeFalse( "the lock is released after the failed start." );
        next.Success.ShouldBeTrue();
        d.Dispose();
    }

    [Test]
    public async Task an_exception_swallowed_by_the_client_keeps_the_values_of_the_new_objects_Async()
    {
        const string name = nameof( an_exception_swallowed_by_the_client_keeps_the_values_of_the_new_objects_Async );
        var d = new ObservableDomain( TestHelper.Monitor, name, startTimer: false, client: new SwallowingClient( name ) );
        IReadOnlyList<ObservableEvent>? events = null;
        d.TransactionDone += ( o, e ) => events = e.Events;

        var result = await d.TryModifyAsync( TestHelper.Monitor, () =>
        {
            new OFragile();
            throw new InvalidOperationException( "Swallowed by the client." );
        } );

        result.Success.ShouldBeTrue( "the client swallowed the exception." );
        events.ShouldNotBeNull()
              .OfType<PropertyChangedEvent>()
              .ShouldContain( e => e.PropertyName == nameof( OFragile.Computed ) && Equals( e.Value, 42 ),
                              "the new object is published with its values." );
        d.Dispose();
    }

    [Test]
    public async Task an_inspector_that_throws_leaves_the_domain_usable_Async()
    {
        const string name = nameof( an_inspector_that_throws_leaves_the_domain_usable_Async );
        var d = new ObservableDomain( TestHelper.Monitor, name, startTimer: false );
        var inspector = (IObservableDomainInspector)d;
        bool inspectorThrows = true;
        bool nextInspectorCalled = false;
        inspector.TransactionDone += e =>
        {
            if( inspectorThrows ) throw new InvalidOperationException( "The inspector throws." );
        };
        inspector.TransactionDone += e => nextInspectorCalled = true;

        var first = await d.TryModifyAsync( TestHelper.Monitor, () => { } );
        inspectorThrows = false;
        first.Success.ShouldBeTrue( "an inspector only observes: its error does not fail the committed transaction." );
        nextInspectorCalled.ShouldBeTrue( "an inspector that throws does not hide the event from the next one." );

        var next = await NextTransactionAsync( d );
        next.IsStartTimeoutError.ShouldBeFalse( "the lock is released after the inspector error." );
        next.Success.ShouldBeTrue();
        d.Dispose();
    }
}
