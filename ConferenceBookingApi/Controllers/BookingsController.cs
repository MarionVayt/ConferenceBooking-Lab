using ConferenceBookingApi.DTOs;
using ConferenceBookingApi.Entities;
using ConferenceBookingApi.Repositories;
using Microsoft.AspNetCore.Mvc;

namespace ConferenceBookingApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public class BookingsController : ControllerBase
{
    private readonly IBookingRepository _bookingRepository;
    private readonly IRoomRepository _roomRepository;

    public BookingsController(IBookingRepository bookingRepository, IRoomRepository roomRepository)
    {
        _bookingRepository = bookingRepository;
        _roomRepository = roomRepository;
    }

    [HttpGet]
    public async Task<IActionResult> GetAllBookings()
    {
        var bookings = await _bookingRepository.GetAllAsync();
        return Ok(bookings.Select(b => new BookingDto(b.Id, b.RoomId, b.StartDate, b.DurationInHours)));
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetBookingById(int id)
    {
        var booking = await _bookingRepository.GetByIdAsync(id);
        if (booking == null) return NotFound();
        return Ok(new BookingDto(booking.Id, booking.RoomId, booking.StartDate, booking.DurationInHours));
    }

    [HttpPost]
    public async Task<IActionResult> CreateBooking([FromBody] CreateBookingDto dto)
    {
        var room = await _roomRepository.GetByIdAsync(dto.RoomId);
        if (room == null) return BadRequest("Залу з таким ID не існує.");

        var booking = new Booking
        {
            RoomId = dto.RoomId,
            StartDate = dto.StartDate,
            DurationInHours = dto.DurationInHours
        };

        var created = await _bookingRepository.AddAsync(booking);
        var resultDto = new BookingDto(created.Id, created.RoomId, created.StartDate, created.DurationInHours);
        return CreatedAtAction(nameof(GetBookingById), new { id = created.Id }, resultDto);
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> UpdateBooking(int id, [FromBody] UpdateBookingDto dto)
    {
        var booking = await _bookingRepository.GetByIdAsync(id);
        if (booking == null) return NotFound();

        var room = await _roomRepository.GetByIdAsync(dto.RoomId);
        if (room == null) return BadRequest("Залу з таким ID не існує.");

        booking.RoomId = dto.RoomId;
        booking.StartDate = dto.StartDate;
        booking.DurationInHours = dto.DurationInHours;

        await _bookingRepository.UpdateAsync(booking);
        return Ok(new BookingDto(booking.Id, booking.RoomId, booking.StartDate, booking.DurationInHours));
    }

    [HttpDelete]
    public async Task<IActionResult> DeleteAllBookings()
    {
        await _bookingRepository.DeleteAllAsync();
        return NoContent();
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteBooking(int id)
    {
        var booking = await _bookingRepository.GetByIdAsync(id);
        if (booking == null) return NotFound();

        await _bookingRepository.DeleteAsync(id);
        return NoContent();
    }
}