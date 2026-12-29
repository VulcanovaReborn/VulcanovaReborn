using System.Reactive.Disposables.Fluent;
using System.Reactive.Disposables;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Reactive;
using System.Reactive.Linq;
using DynamicData;
using Prism.Navigation;
using ReactiveUI;
using ReactiveUI.SourceGenerators;
using Vulcanova.Core.Layout.Controls;
using Vulcanova.Core.Mvvm;
using Vulcanova.Features.Shared;

namespace Vulcanova.Features.Messages.Compose;

public partial class ComposeMessageViewModel : ViewModelBase, IInitialize
{
    private readonly ObservableAsPropertyHelper<IEnumerable<AddressBookEntry>> _addressBookEntries;
    public IEnumerable<AddressBookEntry> AddressBookEntries => _addressBookEntries?.Value;

    public ReadOnlyObservableCollection<AddressBookEntry> FilteredAddressBookEntries => _filteredAddressBookEntries;
    private readonly ReadOnlyObservableCollection<AddressBookEntry> _filteredAddressBookEntries;

    private ReactiveCommand<Unit, IEnumerable<AddressBookEntry>> GetAddressBookEntries { get; }

    [Reactive] public partial bool IsPickingRecipient { get; set; }
    [Reactive] public partial string RecipientFilter { get; set; } = string.Empty;

    [Reactive] public partial Guid? MessageBoxId { get; private set; }

    public ReactiveCommand<AddressBookEntry, Unit> SelectRecipient { get; }

    [Reactive] public partial AddressBookEntry Recipient { get; set; }

    [Reactive] public partial string Subject { get; set; } = string.Empty;

    [Reactive] public partial string Content { get; set; } = string.Empty;

    public ReactiveCommand<Unit, Unit> Send { get; }

    private readonly MessageDrafts _drafts;
    private Message _inReplyTo;

    public ComposeMessageViewModel(
        IAddressBookProvider addressBookProvider,
        IMessageSender messageSender,
        MessageDrafts drafts,
        AccountContext accountContext,
        INavigationService navigationService) : base(navigationService)
    {
        _drafts = drafts;

        var currentEntriesSource = new SourceList<AddressBookEntry>();

        var observableFilter = this.WhenAnyValue(vm => vm.RecipientFilter)
            .Select<string, Func<AddressBookEntry, bool>>(value => entry =>
                CultureInfo.InvariantCulture.CompareInfo.IndexOf(entry.Name, value, CompareOptions.IgnoreNonSpace | CompareOptions.IgnoreCase) != -1);

        currentEntriesSource
            .Connect()
            .Filter(observableFilter)
            .ObserveOn(RxSchedulers.MainThreadScheduler)
            .Bind(out _filteredAddressBookEntries)
            .Subscribe();

        GetAddressBookEntries = ReactiveCommand.CreateFromObservable((Unit _) =>
            addressBookProvider.GetAddressBookEntriesForBox(accountContext.Account.Id, MessageBoxId!.Value));

        _addressBookEntries = GetAddressBookEntries.ToProperty(this, vm => vm.AddressBookEntries);

        this.WhenAnyValue(vm => vm.AddressBookEntries)
            .WhereNotNull()
            .Subscribe(x =>
            {
                currentEntriesSource.Edit(update =>
                {
                    update.Clear();
                    update.AddRange(x);
                });
            });

        this.WhenAnyValue(vm => vm.MessageBoxId)
            .WhereNotNull()
            .Select(_ => Unit.Default)
            .InvokeCommand(GetAddressBookEntries);

        this.WhenAnyValue(vm => vm.RecipientFilter)
            .Subscribe(_ =>
            {
                if (IsPickingRecipient)
                {
                    Recipient = null;
                }
            });

        SelectRecipient = ReactiveCommand.Create<AddressBookEntry, Unit>(entry =>
        {
            IsPickingRecipient = false;
            Recipient = entry;
            RecipientFilter = entry.Name;

            return default;
        });

        var canSend = this.WhenAnyValue(
                vm => vm.Recipient,
                vm => vm.Content,
                vm => vm.Subject)
            .Select(values => values.Item1 != null
                              && !string.IsNullOrEmpty(values.Item2)
                              && !string.IsNullOrEmpty(values.Item3));

        Send = ReactiveCommand.CreateFromTask(async _
                =>
            {
                await messageSender.SendMessageAsync(accountContext.Account.Id, Recipient, Subject, Content, 
                    _inReplyTo);

                Disposables.Clear();
                drafts.Remove(MessageBoxId!.Value, _inReplyTo?.Id.VulcanId);

                await navigationService.GoBackAsync();
            },
            canExecute: canSend);
    }

    public void Initialize(INavigationParameters parameters)
    {
        MessageBoxId = (Guid) parameters[nameof(MessageBoxId)];

        if (parameters.TryGetValue<Message>("InReplyTo", out var message))
        {
            var originalContent = HtmlText.ToMultilineText(message.Content ?? string.Empty);

            Content = $"\n\nOd: {message.Sender.Name}\nData: {message.DateSent:G}\n\n{originalContent}";
            Subject = $"RE: {message.Subject}";

            // TODO: Perhaps try to look-up the entry in the DB?
            Recipient = new AddressBookEntry
            {
                Id = message.Sender.GlobalKey,
                MessageBoxId = MessageBoxId.Value,
                Name = message.Sender.Name
            };

            RecipientFilter = message.Sender.Name;

            _inReplyTo = message;
        }

        if (_drafts.Find(MessageBoxId.Value, _inReplyTo?.Id.VulcanId) is { } draft)
        {
            (Recipient, RecipientFilter, Subject, Content) = draft;
        }

        this.WhenAnyValue(vm => vm.Recipient, vm => vm.RecipientFilter, vm => vm.Subject, vm => vm.Content,
                (recipient, filter, subject, content) => new MessageDraft(recipient, filter, subject, content))
            .Skip(1)
            .Subscribe(changed => _drafts.Save(MessageBoxId.Value, _inReplyTo?.Id.VulcanId, changed))
            .DisposeWith(Disposables);
    }
}