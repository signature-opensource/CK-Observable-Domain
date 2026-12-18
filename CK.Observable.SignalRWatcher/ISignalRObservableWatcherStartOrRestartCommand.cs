using CK.Cris;

namespace CK.Observable.SignalRWatcher;

public partial interface ISignalRObservableWatcherStartOrRestartCommand : ICommand<string>
{
    public string ClientId { get; set; }
    public string DomainName { get; set; }
    public int TransactionNumber { get; set; }
}
