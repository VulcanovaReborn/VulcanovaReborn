using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AutoMapper;
using Vulcanova.Core.Uonet;
using Vulcanova.Features.Auth.Accounts;
using Vulcanova.Uonet;
using Vulcanova.Uonet.Api.Auth;
using Microsoft.Maui.Devices;
using Vulcanova.Core.Journal;

namespace Vulcanova.Features.Auth;

public class AuthenticationService : IAuthenticationService
{
    private readonly IApiClientFactory _apiClientFactory;
    private readonly IMapper _mapper;
    private readonly IAccountRepository _accountRepository;
    private readonly JournalClientProvider _journal;

    public AuthenticationService(
        IApiClientFactory apiClientFactory,
        IMapper mapper,
        IAccountRepository accountRepository,
        JournalClientProvider journal)
    {
        _apiClientFactory = apiClientFactory;
        _mapper = mapper;
        _accountRepository = accountRepository;
        _journal = journal;
    }

    public async Task<Account[]> AuthenticateWithProviderAsync(JournalProvider provider,
        IReadOnlyDictionary<string, string> fields)
    {
        return await AssignIdsAsync(await _journal.Client.SignInAsync(provider, fields));
    }

    public async Task<Account[]> AuthenticateWithTokenAsync(string token, string pin, string instanceUrl)
    {
        return await AssignIdsAsync(await _journal.Client.SignInWithTokenAsync(token, pin, instanceUrl));
    }

    public async Task<Account[]> AuthenticateWithFebeAsync(string instanceUrl)
    {
        var identity = ClientIdentityProvider.CreateClientIdentity();

        var x509Certificate2 = identity.Certificate;

        var device = $"Vulcanova Reborn – {DeviceInfo.Name}";

        var request = new RegisterClientRequest
        {
            OS = Constants.AppOs,
            DeviceModel = device,
            Certificate = Convert.ToBase64String(x509Certificate2.RawData),
            CertificateType = "X509",
            CertificateThumbprint = x509Certificate2.Thumbprint,
            SelfIdentifier = Guid.NewGuid().ToString()
        };

        var client = _apiClientFactory.GetAuthenticated(identity, instanceUrl);

        await client.PostAsync(RegisterClientRequest.ApiEndpoint, request);

        await ClientIdentityStore.SaveIdentityAsync(identity);

        var registerHebeResponse = await client.GetAsync(RegisterHebeClientQuery.ApiEndpoint, new RegisterHebeClientQuery());

        var accounts = registerHebeResponse.Envelope
            .Where(a => a.Login != null && a.Periods is { Length: > 0 })
            .Select(_mapper.Map<Account>)
            .ToArray();

        foreach (var account in accounts)
        {
            // in some rare cases, the data will contain duplicated periods
            account.Periods = account.Periods.GroupBy(p => p.Id).Select(g => g.First()).ToList();
            account.IdentityThumbprint = identity.Certificate.Thumbprint;
            account.Id = await _accountRepository.GetNextAccountIdAsync();
        }

        return accounts;
    }

    private async Task<Account[]> AssignIdsAsync(Account[] accounts)
    {
        foreach (var account in accounts)
        {
            account.Id = await _accountRepository.GetNextAccountIdAsync();
        }

        return accounts;
    }
}
