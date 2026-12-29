using System;
using System.Linq;
using Microsoft.Maui.ApplicationModel.DataTransfer;
using Mopups.Services;
using Vulcanova.Resources;

namespace Vulcanova.Core.Layout.Controls;

public partial class ErrorDetailsPopup
{
    private readonly string _details;

    public ErrorDetailsPopup(string details)
    {
        InitializeComponent();
        _details = details;
        DetailsLabel.Text = details;
    }

    private async void OnCopyClicked(object sender, EventArgs e)
    {
        try
        {
            await Clipboard.Default.SetTextAsync(_details);
            CopyButton.Text = Strings.CopiedErrorButton;
        }
        catch (Exception ex)
        {
            CopyButton.Text = ex.GetType().Name;
        }
    }

    private async void OnIgnoreClicked(object sender, EventArgs e)
    {
        if (MopupService.Instance.PopupStack.Contains(this))
        {
            await MopupService.Instance.RemovePageAsync(this);
        }
    }
}
