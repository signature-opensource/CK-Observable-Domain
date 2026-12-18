using CK.Cris;

namespace CK.Observable.ServerSample.App;

public partial interface ISliderCommand : ICommand
{
    public float SliderValue { get; set; }
}
