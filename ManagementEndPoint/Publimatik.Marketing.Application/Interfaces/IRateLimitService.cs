namespace Publimatik.Marketing.Application.Interfaces
{
    public interface IRateLimitService
    {
        // Méthodes minimales pour permettre la compilation
        Task<bool> CanMakeRequestAsync(string platform, string endpoint);
        Task<TimeSpan> GetWaitTimeAsync(string platform, string endpoint);
        Task RecordRequestAsync(string platform, string endpoint, int remaining, TimeSpan window);
        Task HandleRateLimitAsync(string platform, string endpoint, int seconds);
    }
}
