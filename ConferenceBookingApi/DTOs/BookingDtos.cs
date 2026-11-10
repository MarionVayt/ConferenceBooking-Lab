namespace ConferenceBookingApi.DTOs;

public record CreateBookingDto(int RoomId, DateTime StartDate, int DurationInHours);
public record UpdateBookingDto(int RoomId, DateTime StartDate, int DurationInHours);
public record BookingDto(int Id, int RoomId, DateTime StartDate, int DurationInHours);