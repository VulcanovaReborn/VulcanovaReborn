using System;

namespace Vulcanova.Core.Uonet;

public class InstanceUrlProvider : IInstanceUrlProvider
{
    public string ExtractInstanceUrlFromRequestUrl(string apiEndpointUrl)
    {
        var uri = new Uri(apiEndpointUrl);
        return uri.GetLeftPart(UriPartial.Authority) + "/" + uri.PathAndQuery.Split('/')[1];
    }
}
