namespace Vulcanova.Core.Uonet;

public interface IInstanceUrlProvider
{
    string ExtractInstanceUrlFromRequestUrl(string apiEndpointUrl);
}
