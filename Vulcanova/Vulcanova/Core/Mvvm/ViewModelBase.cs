using System.Reactive.Disposables;
using Prism.Navigation;
using ReactiveUI;

namespace Vulcanova.Core.Mvvm;

public abstract class ViewModelBase : ReactiveObject, IDestructible
{
    protected readonly INavigationService NavigationService;

    protected CompositeDisposable Disposables { get; } = new();

    protected ViewModelBase(INavigationService navigationService) => NavigationService = navigationService;

    public void Destroy() => Disposables.Dispose();
}