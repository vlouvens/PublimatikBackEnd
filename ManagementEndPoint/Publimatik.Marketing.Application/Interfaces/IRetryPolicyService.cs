namespace Publimatik.Marketing.Application.Interfaces
{
    public interface IRetryPolicyService
    {
        // Méthodes minimales pour permettre la compilation
        Task<T> ExecuteWithRetryAsync<T>(Func<Task<T>> action, string operationName, string? platform = null, int initialRetryCount = 0, int? maxRetries = null);
        Task<HttpResponseMessage> SendWithRetryAsync(HttpClient client, HttpRequestMessage request, string platform);

        Task<T> ExecuteWithRetryAsync<T>(Func<Task<T>> action, string operationName, string? platform = null);
        Task ExecuteWithRetryAsync(Func<Task> action, string operationName, string? platform = null);
        Task<HttpResponseMessage> SendWithRetryAsync(HttpClient httpClient, HttpRequestMessage request, string platform, CancellationToken cancellationToken = default);
    }
}
