using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Security.Cryptography;
using System.Text;
using LiteDB;
using Vulcanova.Core.Data;
using Vulcanova.Uonet.Api.Common.Models;

namespace Vulcanova.Features.Homework;

public class Homework : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler PropertyChanged;

    public AccountEntityId Id { get; set; }
    public Guid Key { get; set; }
    public int PupilId { get; set; }
    public int HomeworkId { get; set; }
    public string Content { get; set; }
    public bool IsAnswerRequired { get; set; }
    public DateTime? DateCreated { get; set; }
    public DateTime Deadline { get; set; }
    public DateTime? AnswerDate { get; set; }
    public DateTime? AnswerDeadline { get; set; }
    public string CreatorName { get; set; }
    public Subject Subject { get; set; }
    public List<Attachment> Attachments { get; set; }
    public bool IsCustom { get; set; }

    [BsonIgnore]
    public bool IsCompleted
    {
        get;
        set
        {
            if (field == value)
            {
                return;
            }

            field = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsCompleted)));
        }
    }

    // Registers do not identify homework, so downloaded entries get a new Id with every sync.
    public string GetCompletionKey() => IsCustom
        ? $"custom/{Id.VulcanId}"
        : Convert.ToHexString(SHA256.HashData(
            Encoding.UTF8.GetBytes($"{Subject?.Name}\n{Deadline:yyyy'-'MM'-'dd}\n{Content}")));
}