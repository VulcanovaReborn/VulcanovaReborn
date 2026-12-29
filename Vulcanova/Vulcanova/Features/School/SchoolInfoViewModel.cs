using System.Reactive.Disposables.Fluent;
using System.Reactive.Disposables;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reactive.Linq;
using Prism.Navigation;
using ReactiveUI;
using ReactiveUI.SourceGenerators;
using Vulcanova.Core.Mvvm;
using Vulcanova.Core.Rx;
using Vulcanova.Features.Auth.AccountPicker;
using Vulcanova.Features.Shared;
using Vulcanova.Resources;

namespace Vulcanova.Features.School;

public partial class SchoolInfoViewModel : ViewModelBase
{
    public ReactiveCommand<bool, SchoolInfo> LoadSchoolInfo { get; }

    private readonly ObservableAsPropertyHelper<SchoolInfo> _schoolInfo;
    public SchoolInfo SchoolInfo => _schoolInfo?.Value;

    private readonly ObservableAsPropertyHelper<IReadOnlyCollection<SchoolInfoField>> _fields;
    public IReadOnlyCollection<SchoolInfoField> Fields => _fields?.Value;

    [Reactive] public partial AccountAwarePageTitleViewModel AccountViewModel { get; private set; }

    public SchoolInfoViewModel(
        INavigationService navigationService,
        AccountContext accountContext,
        AccountAwarePageTitleViewModel accountViewModel,
        ISchoolInfoService service) : base(navigationService)
    {
        AccountViewModel = accountViewModel.DisposeWith(Disposables);

        var account = accountContext.WhenAnyValue(ctx => ctx.Account).WhereNotNull();

        LoadSchoolInfo = ReactiveCommand.CreateFromObservable((bool forceSync) =>
            service.GetSchoolInfo(accountContext.Account, forceSync).TakeUntilOtherAccount(accountContext));

        _schoolInfo = LoadSchoolInfo.ToProperty(this, vm => vm.SchoolInfo);

        _fields = LoadSchoolInfo.Select(CreateFields).ToProperty(this, vm => vm.Fields);

        account
            .Select(_ => false)
            .InvokeCommandWhenReady(LoadSchoolInfo)
            .DisposeWith(Disposables);
    }

    private static IReadOnlyCollection<SchoolInfoField> CreateFields(SchoolInfo info)
    {
        SchoolInfoField[] fields =
        [
            SchoolInfoField.Text(Strings.SchoolAddressLabel, info.Address),
            SchoolInfoField.Text(Strings.SchoolHeadTeacherLabel, info.HeadTeacher),
            info.WebsiteUrl == null ? null : SchoolInfoField.Website(Strings.SchoolWebsiteLabel, info.WebsiteUrl),
            info.Email == null ? null : SchoolInfoField.Email(Strings.SchoolEmailLabel, info.Email),
            ..info.PhoneNumbers.Select(x => SchoolInfoField.Phone(Strings.SchoolPhoneLabel, x))
        ];

        return fields.Where(x => !string.IsNullOrWhiteSpace(x?.Value)).ToArray();
    }
}
