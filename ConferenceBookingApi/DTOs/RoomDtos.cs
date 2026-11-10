namespace ConferenceBookingApi.DTOs;

public record CreateRoomDto(string Name, int Capacity, decimal BasePricePerHour);
public record UpdateRoomDto(string Name, int Capacity, decimal BasePricePerHour);
public record RoomDto(int Id, string Name, int Capacity, decimal BasePricePerHour);