namespace ConferenceBookingApi.Entities;

public class Booking
{
    public int Id { get; set; }
    public int RoomId { get; set; }
    public Room? Room { get; set; }
    public DateTime StartDate { get; set; }
    public int DurationInHours { get; set; }
}