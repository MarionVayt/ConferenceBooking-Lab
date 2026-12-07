using ConferenceBookingApi.Configuration;
using ConferenceBookingApi.DTOs;
using ConferenceBookingApi.Entities;
using ConferenceBookingApi.Repositories;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace ConferenceBookingApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public class BookingsController : ControllerBase
{
    private readonly IBookingRepository _bookingRepository;
    private readonly IRoomRepository _roomRepository;
    private readonly IOptionsSnapshot<BookingSettings> _settings;
    private readonly ILogger<BookingsController> _logger;

    public BookingsController(
        IBookingRepository bookingRepository,
        IRoomRepository roomRepository,
        IOptionsSnapshot<BookingSettings> settings,
        ILogger<BookingsController> logger)
    {
        _bookingRepository = bookingRepository;
        _roomRepository = roomRepository;
        _settings = settings;
        _logger = logger;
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
        var config = _settings.Value;

        var room = await _roomRepository.GetByIdAsync(dto.RoomId);
        if (room == null) return BadRequest("Залу з таким ID не існує.");

        // 1. Перевірка робочих годин із конфігурації BookingSettings
        var endHour = dto.StartDate.AddHours(dto.DurationInHours);
        if (dto.StartDate.Hour < config.WorkingHourStart ||
            endHour.Hour > config.WorkingHourEnd ||
            (endHour.Hour == config.WorkingHourEnd && endHour.Minute > 0) ||
            endHour.Date > dto.StartDate.Date)
        {
            _logger.LogWarning("[BookingsController] Відхилено бронювання поза робочими годинами ({Start}:00 - {End}:00).",
                config.WorkingHourStart, config.WorkingHourEnd);
            return BadRequest($"Бронювання дозволено лише в робочі години центру: з {config.WorkingHourStart:D2}:00 до {config.WorkingHourEnd:D2}:00 (згідно з конфігурацією).");
        }

        // 2. Перевірка перетину бронювань (якщо AllowOverlappingBookings == false у конфігурації)
        if (!config.AllowOverlappingBookings)
        {
            var hasOverlap = await _bookingRepository.HasOverlappingBookingAsync(dto.RoomId, dto.StartDate, dto.DurationInHours);
            if (hasOverlap)
            {
                _logger.LogWarning("[BookingsController] Конфлікт часу для залу ID={RoomId}. AllowOverlappingBookings=false.", dto.RoomId);
                return Conflict("Зал уже заброньовано на вказаний часовий інтервал (накладання заборонено налаштуванням AllowOverlappingBookings).");
            }
        }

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
        var config = _settings.Value;

        var booking = await _bookingRepository.GetByIdAsync(id);
        if (booking == null) return NotFound();

        var room = await _roomRepository.GetByIdAsync(dto.RoomId);
        if (room == null) return BadRequest("Залу з таким ID не існує.");

        var endHour = dto.StartDate.AddHours(dto.DurationInHours);
        if (dto.StartDate.Hour < config.WorkingHourStart ||
            endHour.Hour > config.WorkingHourEnd ||
            (endHour.Hour == config.WorkingHourEnd && endHour.Minute > 0) ||
            endHour.Date > dto.StartDate.Date)
        {
            return BadRequest($"Бронювання дозволено лише в робочі години центру: з {config.WorkingHourStart:D2}:00 до {config.WorkingHourEnd:D2}:00.");
        }

        if (!config.AllowOverlappingBookings)
        {
            var hasOverlap = await _bookingRepository.HasOverlappingBookingAsync(dto.RoomId, dto.StartDate, dto.DurationInHours, id);
            if (hasOverlap)
            {
                return Conflict("Зал уже заброньовано на вказаний часовий інтервал (накладання заборонено конфігурацією).");
            }
        }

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