using System.Globalization;
using EasyUpdate.Data.Entities;

namespace EasyUpdate.Helpers
{
    // Wording and date formats shared by the views. The UI is in English, so
    // dates use a fixed culture instead of mixing in the server's language.
    public static class Display
    {
        public static string When(DateTime value) =>
            value.ToString("ddd d MMM yyyy, HH:mm", CultureInfo.InvariantCulture);

        public static string When(DateTime? value, string fallback) =>
            value.HasValue ? When(value.Value) : fallback;

        // "in 3 hours", "in 2 days", or "due now" once the start time has passed
        public static string Until(DateTime start, DateTime now)
        {
            var left = start - now;
            if (left <= TimeSpan.Zero) return "due now";
            if (left.TotalMinutes < 1) return "in less than a minute";
            if (left.TotalHours < 1) return "in " + Count((int)left.TotalMinutes, "minute");
            if (left.TotalDays < 1) return "in " + Count((int)left.TotalHours, "hour");
            return "in " + Count((int)left.TotalDays, "day");
        }

        public static string Label(UpdateStatus status) =>
            status == UpdateStatus.RolledBack ? "Rolled back" : status.ToString();

        // The app's current version is only the "from" version until the update has run
        public static bool IsActive(UpdateStatus status) =>
            status is UpdateStatus.Pending or UpdateStatus.Running;

        private static string Count(int n, string unit) => n == 1 ? $"1 {unit}" : $"{n} {unit}s";
    }
}
