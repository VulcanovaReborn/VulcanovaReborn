using System;
using System.Collections.Generic;
using System.Linq;
using Vulcanova.Core.Data;

namespace Vulcanova.Features.Messages;

public class MessageBox
{
    public AccountEntityId Id { get; set; }
    public Guid GlobalKey { get; set; }
    public string Name { get; set; }
    public bool IsSelected { get; set; }
}

public static class MessageBoxExtensions
{
    public static MessageBox SelectedOrFirst(this IEnumerable<MessageBox> boxes)
    {
        var messageBoxes = boxes.ToArray();

        return messageBoxes.SingleOrDefault(x => x.IsSelected) ?? messageBoxes.FirstOrDefault();
    }
}