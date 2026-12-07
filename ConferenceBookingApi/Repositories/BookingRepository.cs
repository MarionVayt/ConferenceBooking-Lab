using ConferenceBookingApi.Data;
using ConferenceBookingApi.Entities;
using Microsoft.EntityFrameworkCore;

namespace ConferenceBookingApi.Repositories;

public class BookingRepository : IBookingRepository
{
    private readonly AppDbContext _context;
    private readonly ILogger<BookingRepository> _logger;

    public BookingRepository(AppDbContext context, ILogger<BookingRepository> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<IEnumerable<Booking>> GetAllAsync()
    {
        _logger.LogInformation("[BookingRepository] Виклик GetAllAsync(): отримання списку всіх бронювань із БД.");
        var bookings = await _context.Bookings.ToListAsync();
        _logger.LogInformation("[BookingRepository] Отримано {Count} бронювань із БД.", bookings.Count);
        return bookings;
    }

    public async Task<Booking?> GetByIdAsync(int id)
    {
        _logger.LogInformation("[BookingRepository] Виклик GetByIdAsync(id={Id}): пошук бронювання в БД.", id);
        var booking = await _context.Bookings.FindAsync(id);
        if (booking == null)
            _logger.LogWarning("[BookingRepository] Бронювання з ID={Id} не знайдено в БД.", id);
        return booking;
    }

    public async Task<Booking> AddAsync(Booking booking)
    {
        _logger.LogInformation("[BookingRepository] Виклик AddAsync(): створення бронювання для залу ID={RoomId} на {StartDate} ({Duration} год.).",
            booking.RoomId, booking.StartDate, booking.DurationInHours);
        _context.Bookings.Add(booking);
        await _context.SaveChangesAsync();
        _logger.LogInformation("[BookingRepository] Бронювання успішно збережено з ID={Id}.", booking.Id);
        return booking;
    }

    public async Task UpdateAsync(Booking booking)
    {
        _logger.LogInformation("[BookingRepository] Виклик UpdateAsync(id={Id}): оновлення бронювання.", booking.Id);
        _context.Bookings.Update(booking);
        await _context.SaveChangesAsync();
    }

    public async Task DeleteAsync(int id)
    {
        _logger.LogInformation("[BookingRepository] Виклик DeleteAsync(id={Id}): видалення бронювання з БД.", id);
        var booking = await _context.Bookings.FindAsync(id);
        if (booking != null)
        {
            _context.Bookings.Remove(booking);
            await _context.SaveChangesAsync();
            _logger.LogInformation("[BookingRepository] Бронювання з ID={Id} успішно видалено.", id);
        }
    }

    public async Task DeleteAllAsync()
    {
        _logger.LogWarning("[BookingRepository] Виклик DeleteAllAsync(): видалення всіх бронювань із БД.");
        _context.Bookings.RemoveRange(_context.Bookings);
        await _context.SaveChangesAsync();
    }

    public async Task<bool> HasOverlappingBookingAsync(int roomId, DateTime startDate, int durationInHours, int? excludeBookingId = null)
    {
        _logger.LogInformation("[BookingRepository] Перевірка перетину часових інтервалів для залу ID={RoomId}.", roomId);
        var existingBookings = await _context.Bookings
            .Where(b => b.RoomId == roomId && (!excludeBookingId.HasValue || b.Id != excludeBookingId.Value))
            .ToListAsync();

        var newEnd = startDate.AddHours(durationInHours);
        return existingBookings.Any(b =>
        {
            var existingEnd = b.StartDate.AddHours(b.DurationInHours);
            return startDate < existingEnd && newEnd > b.StartDate;
        });
    }
}