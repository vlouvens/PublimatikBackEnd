namespace Publimatik.Marketing.Application.Features.Calendar.Contracts
{
    public class GetCalendarQuery
    {
        public Guid UserId { get; set; }
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
    }

    public class GetCalendarByDateQuery
    {
        public Guid UserId { get; set; }
        public DateTime Date { get; set; }
    }

    public class SyncCalendarCommand
    {
        public Guid UserId { get; set; }
        public string Provider { get; set; } = string.Empty;
        public string AccessToken { get; set; } = string.Empty;
    }

    public class ExportCalendarQuery
    {
        public Guid UserId { get; set; }
        public DateTime? StartDate { get; set; }
        public DateTime? EndDate { get; set; }
    }
}
