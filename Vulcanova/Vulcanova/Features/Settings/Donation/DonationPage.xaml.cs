using System;
using Microsoft.Maui.ApplicationModel.DataTransfer;
using Vulcanova.Resources;

namespace Vulcanova.Features.Settings.Donation;

public partial class DonationPage
{
    private const string WebsiteUrl = "https://vulcanova.cvp.ovh";

    public DonationPage()
    {
        InitializeComponent();
    }

    private async void OnRecommendClicked(object sender, EventArgs e) =>
        await Share.Default.RequestAsync(new ShareTextRequest
        {
            Text = $"{Strings.DonationRecommendMessage} {WebsiteUrl}"
        });
}
