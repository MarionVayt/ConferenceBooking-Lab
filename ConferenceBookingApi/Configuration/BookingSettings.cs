namespace ConferenceBookingApi.Configuration;

public class BookingSettings
{
    public const string SectionName = "BookingSettings";

    public int MaxBookingDurationHours { get; set; } = 8;
    public int WorkingHourStart { get; set; } = 8;
    public int WorkingHourEnd { get; set; } = 22;
    public bool AllowOverlappingBookings { get; set; } = false;
    public int CacheDurationSeconds { get; set; } = 60;
}