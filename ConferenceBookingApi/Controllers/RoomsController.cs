using ConferenceBookingApi.Configuration;
using ConferenceBookingApi.DTOs;
using ConferenceBookingApi.Entities;
using ConferenceBookingApi.Repositories;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;

namespace ConferenceBookingApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public class RoomsController : ControllerBase
{
    private readonly IRoomRepository _roomRepository;
    private readonly IMemoryCache _cache;
    private readonly IOptionsSnapshot<BookingSettings> _settings;
    private readonly ILogger<RoomsController> _logger;

    private const string AllRoomsCacheKey = "rooms_all";
    private static readonly HashSet<string> _cacheKeys = new();

    public RoomsController(
        IRoomRepository roomRepository,
        IMemoryCache cache,
        IOptionsSnapshot<BookingSettings> settings,
        ILogger<RoomsController> logger)
    {
        _roomRepository = roomRepository;
        _cache = cache;
        _settings = settings;
        _logger = logger;
    }

    [HttpGet]
    public async Task<IActionResult> GetAllRooms()
    {
        if (_cache.TryGetValue(AllRoomsCacheKey, out List<RoomDto>? cachedRooms) && cachedRooms != null)
        {
            _logger.LogInformation("[RoomsController] Cache HIT: список залів повернуто з IMemoryCache без запиту до БД.");
            return Ok(cachedRooms);
        }

        _logger.LogInformation("[RoomsController] Cache MISS: звернення до репозиторію для завантаження списку залів.");
        var rooms = await _roomRepository.GetAllAsync();
        var roomDtos = rooms.Select(r => new RoomDto(r.Id, r.Name, r.Capacity, r.BasePricePerHour)).ToList();

        var ttl = TimeSpan.FromSeconds(_settings.Value.CacheDurationSeconds);
        _cache.Set(AllRoomsCacheKey, roomDtos, ttl);
        lock (_cacheKeys) { _cacheKeys.Add(AllRoomsCacheKey); }

        _logger.LogInformation("[RoomsController] Список залів збережено в кеш на {Seconds} сек.", _settings.Value.CacheDurationSeconds);
        return Ok(roomDtos);
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetRoomById(int id)
    {
        var cacheKey = $"room_{id}";
        if (_cache.TryGetValue(cacheKey, out RoomDto? cachedRoom) && cachedRoom != null)
        {
            _logger.LogInformation("[RoomsController] Cache HIT: зал ID={Id} повернуто з IMemoryCache.", id);
            return Ok(cachedRoom);
        }

        _logger.LogInformation("[RoomsController] Cache MISS: пошук залу ID={Id} через репозиторій.", id);
        var room = await _roomRepository.GetByIdAsync(id);
        if (room == null) return NotFound();

        var dto = new RoomDto(room.Id, room.Name, room.Capacity, room.BasePricePerHour);
        var ttl = TimeSpan.FromSeconds(_settings.Value.CacheDurationSeconds);
        _cache.Set(cacheKey, dto, ttl);
        lock (_cacheKeys) { _cacheKeys.Add(cacheKey); }

        return Ok(dto);
    }

    [HttpPost]
    public async Task<IActionResult> CreateRoom([FromBody] CreateRoomDto dto)
    {
        var room = new Room
        {
            Name = dto.Name,
            Capacity = dto.Capacity,
            BasePricePerHour = dto.BasePricePerHour
        };

        var created = await _roomRepository.AddAsync(room);
        InvalidateRoomsCache();

        var resultDto = new RoomDto(created.Id, created.Name, created.Capacity, created.BasePricePerHour);
        return CreatedAtAction(nameof(GetRoomById), new { id = created.Id }, resultDto);
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> UpdateRoom(int id, [FromBody] UpdateRoomDto dto)
    {
        var room = await _roomRepository.GetByIdAsync(id);
        if (room == null) return NotFound();

        room.Name = dto.Name;
        room.Capacity = dto.Capacity;
        room.BasePricePerHour = dto.BasePricePerHour;

        await _roomRepository.UpdateAsync(room);
        InvalidateRoomsCache();

        return Ok(new RoomDto(room.Id, room.Name, room.Capacity, room.BasePricePerHour));
    }

    [HttpDelete]
    public async Task<IActionResult> DeleteAllRooms()
    {
        await _roomRepository.DeleteAllAsync();
        InvalidateRoomsCache();
        return NoContent();
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteRoom(int id)
    {
        var room = await _roomRepository.GetByIdAsync(id);
        if (room == null) return NotFound();

        await _roomRepository.DeleteAsync(id);
        InvalidateRoomsCache();
        return NoContent();
    }

    [HttpGet("{id}/bookings")]
    public async Task<IActionResult> GetBookingsForRoom(int id)
    {
        var room = await _roomRepository.GetByIdAsync(id);
        if (room == null) return NotFound("Зал не знайдено");

        var bookings = await _roomRepository.GetBookingsByRoomIdAsync(id);
        return Ok(bookings.Select(b => new BookingDto(b.Id, b.RoomId, b.StartDate, b.DurationInHours)));
    }

    private void InvalidateRoomsCache()
    {
        lock (_cacheKeys)
        {
            foreach (var key in _cacheKeys)
            {
                _cache.Remove(key);
            }
            _cacheKeys.Clear();
        }
        _logger.LogInformation("[RoomsController] Cache INVALIDATED: кеш залів очищено після зміни даних.");
    }
}