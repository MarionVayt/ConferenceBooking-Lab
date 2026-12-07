using ConferenceBookingApi.Data;
using ConferenceBookingApi.Entities;
using Microsoft.EntityFrameworkCore;

namespace ConferenceBookingApi.Repositories;

public class RoomRepository : IRoomRepository
{
    private readonly AppDbContext _context;
    private readonly ILogger<RoomRepository> _logger;

    public RoomRepository(AppDbContext context, ILogger<RoomRepository> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<IEnumerable<Room>> GetAllAsync()
    {
        _logger.LogInformation("[RoomRepository] Виклик GetAllAsync(): отримання списку всіх залів із БД.");
        var rooms = await _context.Rooms.ToListAsync();
        _logger.LogInformation("[RoomRepository] Отримано {Count} залів із БД.", rooms.Count);
        return rooms;
    }

    public async Task<Room?> GetByIdAsync(int id)
    {
        _logger.LogInformation("[RoomRepository] Виклик GetByIdAsync(id={Id}): пошук залу в БД.", id);
        var room = await _context.Rooms.FindAsync(id);
        if (room == null)
            _logger.LogWarning("[RoomRepository] Зал із ID={Id} не знайдено в БД.", id);
        return room;
    }

    public async Task<Room> AddAsync(Room room)
    {
        _logger.LogInformation("[RoomRepository] Виклик AddAsync(): створення залу '{Name}' (місткість: {Capacity}).", room.Name, room.Capacity);
        _context.Rooms.Add(room);
        await _context.SaveChangesAsync();
        _logger.LogInformation("[RoomRepository] Зал '{Name}' успішно збережено з ID={Id}.", room.Name, room.Id);
        return room;
    }

    public async Task UpdateAsync(Room room)
    {
        _logger.LogInformation("[RoomRepository] Виклик UpdateAsync(id={Id}): оновлення даних залу '{Name}'.", room.Id, room.Name);
        _context.Rooms.Update(room);
        await _context.SaveChangesAsync();
    }

    public async Task DeleteAsync(int id)
    {
        _logger.LogInformation("[RoomRepository] Виклик DeleteAsync(id={Id}): видалення залу з БД.", id);
        var room = await _context.Rooms.FindAsync(id);
        if (room != null)
        {
            _context.Rooms.Remove(room);
            await _context.SaveChangesAsync();
            _logger.LogInformation("[RoomRepository] Зал із ID={Id} успішно видалено.", id);
        }
    }

    public async Task DeleteAllAsync()
    {
        _logger.LogWarning("[RoomRepository] Виклик DeleteAllAsync(): видалення всіх залів із БД.");
        _context.Rooms.RemoveRange(_context.Rooms);
        await _context.SaveChangesAsync();
    }

    public async Task<IEnumerable<Booking>> GetBookingsByRoomIdAsync(int roomId)
    {
        _logger.LogInformation("[RoomRepository] Виклик GetBookingsByRoomIdAsync(roomId={RoomId}): завантаження бронювань залу.", roomId);
        return await _context.Bookings.Where(b => b.RoomId == roomId).ToListAsync();
    }
}