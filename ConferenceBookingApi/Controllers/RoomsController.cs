using ConferenceBookingApi.DTOs;
using ConferenceBookingApi.Entities;
using ConferenceBookingApi.Repositories;
using Microsoft.AspNetCore.Mvc;

namespace ConferenceBookingApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public class RoomsController : ControllerBase
{
    private readonly IRoomRepository _roomRepository;

    public RoomsController(IRoomRepository roomRepository)
    {
        _roomRepository = roomRepository;
    }

    [HttpGet]
    public async Task<IActionResult> GetAllRooms()
    {
        var rooms = await _roomRepository.GetAllAsync();
        return Ok(rooms.Select(r => new RoomDto(r.Id, r.Name, r.Capacity, r.BasePricePerHour)));
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetRoomById(int id)
    {
        var room = await _roomRepository.GetByIdAsync(id);
        if (room == null) return NotFound();
        return Ok(new RoomDto(room.Id, room.Name, room.Capacity, room.BasePricePerHour));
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
        return Ok(new RoomDto(room.Id, room.Name, room.Capacity, room.BasePricePerHour));
    }

    [HttpDelete]
    public async Task<IActionResult> DeleteAllRooms()
    {
        await _roomRepository.DeleteAllAsync();
        return NoContent();
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteRoom(int id)
    {
        var room = await _roomRepository.GetByIdAsync(id);
        if (room == null) return NotFound();

        await _roomRepository.DeleteAsync(id);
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
}