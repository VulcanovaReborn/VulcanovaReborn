using System;
using System.Threading.Tasks;
using Microsoft.Maui.ApplicationModel;
using Microsoft.Maui.ApplicationModel.DataTransfer;
using Vulcanova.Resources;

namespace Vulcanova.Features.Settings.Donation;

public partial class DonationWalletView
{
    private static readonly TimeSpan CopyConfirmationDuration = TimeSpan.FromSeconds(2);

    private string _address;

    public string Currency
    {
        get => CurrencyLabel.Text;
        set => CurrencyLabel.Text = value;
    }

    public string Logo
    {
        get => LogoImage.Source;
        set => LogoImage.Source = value;
    }

    public string UriScheme { get; set; }

    public string Address
    {
        get => _address;
        set
        {
            _address = value;
            Actions.IsVisible = !string.IsNullOrEmpty(value);
            AddressLabel.Text = Actions.IsVisible ? value : Strings.DonationAddressMissing;
        }
    }

    public DonationWalletView()
    {
        InitializeComponent();
    }

    private async void OnOpenWalletClicked(object sender, EventArgs e)
    {
        if (!await TryOpenWalletAsync())
        {
            await CopyAddressAsync();
        }
    }

    private async void OnCopyClicked(object sender, EventArgs e) => await CopyAddressAsync();

    private async Task<bool> TryOpenWalletAsync()
    {
        try
        {
            return await Launcher.Default.OpenAsync(new Uri($"{UriScheme}:{Address}"));
        }
        catch (Exception)
        {
            return false;
        }
    }

    private async Task CopyAddressAsync()
    {
        await Clipboard.Default.SetTextAsync(Address);

        CopyButton.Text = Strings.DonationAddressCopied;
        await Task.Delay(CopyConfirmationDuration);
        CopyButton.Text = Strings.DonationCopyAddress;
    }
}
