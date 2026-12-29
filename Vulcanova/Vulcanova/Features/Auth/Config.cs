using System.Linq;
using System.Reflection;
using DryIoc;
using Prism.Ioc;
using Vulcanova.Core.Layout;
using Vulcanova.Features.Auth.AccountPicker;
using Vulcanova.Features.Auth.FebeSigningIn;
using Vulcanova.Features.Auth.Intro;
using Vulcanova.Features.Auth.ScanningQrCode;
using Vulcanova.Features.Auth.ProviderSigningIn;

namespace Vulcanova.Features.Auth;

public static class Config
{
    public static void RegisterAuth(this IContainerRegistry container)
    {
        container.RegisterScoped<AccountsManager>();
        container.RegisterScoped<IAccountRepository, AccountRepository>();

        container.RegisterForNavigation<OnboardingNavigationPage, ErrorHandlingNavigationPageViewModel>();
        container.RegisterForNavigation<IntroView>();
        container.RegisterForNavigation<AddAccountView>();
        container.RegisterForNavigation<ProviderSignInView>();
        container.RegisterForNavigation<FebeSignInView>();
        container.RegisterForNavigation<QrScannerView>();
        container.RegisterForNavigation<EnterPinCodeView>();
        container.RegisterForNavigation<AccountPickerView>();

        container.Register<AccountAwarePageTitleViewModel>();
        container.RegisterScoped<IAccountSyncService, AccountSyncService>();

        container.RegisterScoped<IAuthenticationService, AuthenticationService>();

        foreach (var cleanUpHook in Assembly.GetExecutingAssembly().GetTypes()
                     .Where(t => !t.IsAbstract && t.IsAssignableTo(typeof(IHasAccountRemovalCleanup))))
        {
            container.RegisterScoped(typeof(IHasAccountRemovalCleanup), cleanUpHook);
        }

        foreach (var contentOwner in Assembly.GetExecutingAssembly().GetTypes()
                     .Where(t => !t.IsAbstract && t.IsAssignableTo(typeof(IHasUserContent))))
        {
            container.RegisterScoped(typeof(IHasUserContent), contentOwner);
        }

        container.RegisterScoped<ExpiredAccountContentKeeper>();
    }
}