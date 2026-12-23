using NUnit.Framework;
using Shouldly;
using System;
using System.Threading.Tasks;

namespace CK.Observable.Domain.Tests;

static class JsonEventCollectorTestExtensions
{
    /// <summary>
    /// Waits until a <see cref="JsonEventCollector.LastEventChanged"/> handler has received the last event of the collector.
    /// The collector sets its <see cref="JsonEventCollector.LastEvent"/> during the transaction but raises the event from
    /// its own loop: a fixed delay after the transaction is exceeded on a loaded machine.
    /// </summary>
    /// <param name="collector">The collector.</param>
    /// <param name="received">The last event that the handler received.</param>
    public static async Task WaitForPushAsync( this JsonEventCollector collector, Func<JsonEventCollector.TransactionEvent?> received )
    {
        var expected = collector.LastEvent.ShouldNotBeNull();
        var limit = DateTime.UtcNow.AddSeconds( 5 );
        while( !ReferenceEquals( received(), expected ) )
        {
            if( DateTime.UtcNow > limit ) Assert.Fail( $"Transaction n°{expected.TransactionNumber} has not been pushed." );
            await Task.Delay( 5 );
        }
    }
}
