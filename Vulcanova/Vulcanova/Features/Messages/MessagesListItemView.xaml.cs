using System.Reactive.Disposables;
using System;
using ReactiveUI;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Graphics;

namespace Vulcanova.Features.Messages;

public partial class MessagesListItemView
{
    public static readonly BindableProperty MessageProperty =
        BindableProperty.Create(nameof(Message), typeof(Message), typeof(MessagesListItemView),
            propertyChanged: MessageChanged);

    public Message Message
    {
        get => (Message) GetValue(MessageProperty);
        set => SetValue(MessageProperty, value);
    }

    private readonly SerialDisposable _readEvents = new();

    public MessagesListItemView()
    {
        InitializeComponent();

        Loaded += (_, _) =>
        {
            UpdateMessageReadIndicator();
            _readEvents.Disposable = MessageBus.Current.Listen<MessageReadEvent>().Subscribe(OnMessageRead);
        };
        Unloaded += (_, _) => _readEvents.Disposable = null;
    }

    private void OnMessageRead(MessageReadEvent @event)
    {
        if (Message == null || @event.MessageBoxId != Message.MessageBoxId || @event.MessageId != Message.Id.VulcanId) return;

        Message.DateRead = @event.DateRead;
        UpdateMessageReadIndicator();
    }

    private static void MessageChanged(BindableObject bindable, object oldValue, object newValue)
    {
        var view = (MessagesListItemView) bindable;

        view.ClippyBoi.IsVisible = ((Message) newValue)?.Attachments.Count > 0;
        view.UpdateMessageReadIndicator();
    }

    private void UpdateMessageReadIndicator()
    {
        MessageSubjectLabel.FontAttributes = Message?.DateRead != null
            ? FontAttributes.None
            : FontAttributes.Bold;
    }
}