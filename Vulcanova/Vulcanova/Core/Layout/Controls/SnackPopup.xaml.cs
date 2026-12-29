using System.Windows.Input;

namespace Vulcanova.Core.Layout.Controls;

public partial class SnackPopup
{
    public string Message { get; }
    public string IconResource { get; }
    public string ActionText { get; }
    public ICommand ActionCommand { get; }
    public object CommandParameter { get; }

    public SnackPopup(
        string title,
        string message,
        string iconResource,
        string actionText,
        ICommand actionCommand,
        object commandParameter)
    {
        Title = title;
        Message = message;
        IconResource = iconResource;
        ActionText = actionText;
        ActionCommand = actionCommand;
        CommandParameter = commandParameter;

        InitializeComponent();
    }
}
