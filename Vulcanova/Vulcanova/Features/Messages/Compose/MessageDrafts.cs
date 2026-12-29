using System.Collections.Generic;
using System;
using System.Collections.Concurrent;

namespace Vulcanova.Features.Messages.Compose;

public sealed class MessageDrafts
{
    private readonly ConcurrentDictionary<(Guid MessageBoxId, Guid? InReplyTo), MessageDraft> _drafts = new();

    public MessageDraft Find(Guid messageBoxId, Guid? inReplyTo) => _drafts.GetValueOrDefault((messageBoxId, inReplyTo));

    public void Save(Guid messageBoxId, Guid? inReplyTo, MessageDraft draft) => _drafts[(messageBoxId, inReplyTo)] = draft;

    public void Remove(Guid messageBoxId, Guid? inReplyTo) => _drafts.TryRemove((messageBoxId, inReplyTo), out _);
}

public sealed record MessageDraft(AddressBookEntry Recipient, string RecipientFilter, string Subject, string Content);
