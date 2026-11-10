using ConferenceBookingApi.Data;
using ConferenceBookingApi.Entities;
using Microsoft.EntityFrameworkCore;

namespace ConferenceBookingApi.Repositories;

public class BookingRepository : IBookingRepository
{
    private readonly AppDbContext _context;

    public BookingRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<IEnumerable<Booking>> GetAllAsync() => await _context.Bookings.ToListAsync();
    public async Task<Booking?> GetByIdAsync(int id) => await _context.Bookings.FindAsync(id);

    public async Task<Booking> AddAsync(Booking booking)
    {
        _context.Bookings.Add(booking);
        await _context.SaveChangesAsync();
        return booking;
    }

    public async Task UpdateAsync(Booking booking)
    {
        _context.Bookings.Update(booking);
        await _context.SaveChangesAsync();
    }

    public async Task DeleteAsync(int id)
    {
        var booking = await _context.Bookings.FindAsync(id);
        if (booking != null)
        {
            _context.Bookings.Remove(booking);
            await _context.SaveChangesAsync();
        }
    }

    public async Task DeleteAllAsync()
    {
        _context.Bookings.RemoveRange(_context.Bookings);
        await _context.SaveChangesAsync();
    }
}