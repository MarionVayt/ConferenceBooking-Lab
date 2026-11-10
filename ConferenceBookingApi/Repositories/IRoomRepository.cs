using ConferenceBookingApi.Entities;

namespace ConferenceBookingApi.Repositories;

public interface IRoomRepository
{
    Task<IEnumerable<Room>> GetAllAsync();
    Task<Room?> GetByIdAsync(int id);
    Task<Room> AddAsync(Room room);
    Task UpdateAsync(Room room);
    Task DeleteAsync(int id);
    Task DeleteAllAsync();
    Task<IEnumerable<Booking>> GetBookingsByRoomIdAsync(int roomId);
}