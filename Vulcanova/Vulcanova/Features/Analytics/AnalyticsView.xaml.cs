using System;
using System.Threading.Tasks;
using Microsoft.Maui.ApplicationModel.DataTransfer;
using Microsoft.Maui.Controls;
using Vulcanova.Resources;

namespace Vulcanova.Features.Analytics;

public partial class AnalyticsView
{
    private const string CopySource = "resource://Vulcanova.Resources.Icons.clipboard.svg";
    private const string CopiedSource = "resource://Vulcanova.Resources.Icons.checkmark-outline.svg";

    private static readonly TimeSpan CopyConfirmationDuration = TimeSpan.FromSeconds(2);

    public AnalyticsView()
    {
        InitializeComponent();
    }

    private async void OnInstallIdTapped(object sender, TappedEventArgs e)
    {
        await Clipboard.Default.SetTextAsync(ViewModel.InstallId);

        ShowCopyIcon(CopiedSource, Strings.CopiedErrorButton);
        await Task.Delay(CopyConfirmationDuration);
        ShowCopyIcon(CopySource, Strings.CopyErrorButton);
    }

    private void ShowCopyIcon(string source, string description)
    {
        CopyIcon.Source = source;
        SemanticProperties.SetDescription(CopyIcon, description);
    }
}
