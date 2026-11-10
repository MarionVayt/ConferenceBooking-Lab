using ConferenceBookingApi.Data;
using ConferenceBookingApi.Entities;
using Microsoft.EntityFrameworkCore;

namespace ConferenceBookingApi.Repositories;

public class RoomRepository : IRoomRepository
{
    private readonly AppDbContext _context;

    public RoomRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<IEnumerable<Room>> GetAllAsync() => await _context.Rooms.ToListAsync();
    public async Task<Room?> GetByIdAsync(int id) => await _context.Rooms.FindAsync(id);

    public async Task<Room> AddAsync(Room room)
    {
        _context.Rooms.Add(room);
        await _context.SaveChangesAsync();
        return room;
    }

    public async Task UpdateAsync(Room room)
    {
        _context.Rooms.Update(room);
        await _context.SaveChangesAsync();
    }

    public async Task DeleteAsync(int id)
    {
        var room = await _context.Rooms.FindAsync(id);
        if (room != null)
        {
            _context.Rooms.Remove(room);
            await _context.SaveChangesAsync();
        }
    }

    public async Task DeleteAllAsync()
    {
        _context.Rooms.RemoveRange(_context.Rooms);
        await _context.SaveChangesAsync();
    }

    public async Task<IEnumerable<Booking>> GetBookingsByRoomIdAsync(int roomId)
        => await _context.Bookings.Where(b => b.RoomId == roomId).ToListAsync();
}