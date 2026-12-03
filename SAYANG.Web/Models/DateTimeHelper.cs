namespace SAYANG.Web.Models
{
    public static class DateTimeHelper
    {
        private static readonly TimeZoneInfo PhTimeZone =
            TimeZoneInfo.FindSystemTimeZoneById("Asia/Manila");

        public static DateTime NowPh =>
            TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, PhTimeZone);
    }

}
