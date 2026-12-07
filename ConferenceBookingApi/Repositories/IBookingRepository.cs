using ConferenceBookingApi.Entities;

namespace ConferenceBookingApi.Repositories;

public interface IBookingRepository
{
    Task<IEnumerable<Booking>> GetAllAsync();
    Task<Booking?> GetByIdAsync(int id);
    Task<Booking> AddAsync(Booking booking);
    Task UpdateAsync(Booking booking);
    Task DeleteAsync(int id);
    Task DeleteAllAsync();
    Task<bool> HasOverlappingBookingAsync(int roomId, DateTime startDate, int durationInHours, int? excludeBookingId = null);
}