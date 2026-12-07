using ConferenceBookingApi.Configuration;
using ConferenceBookingApi.DTOs;
using FluentValidation;
using Microsoft.Extensions.Options;

namespace ConferenceBookingApi.Validators;

public class CreateBookingDtoValidator : AbstractValidator<CreateBookingDto>
{
    public CreateBookingDtoValidator(IOptionsSnapshot<BookingSettings> settingsOptions)
    {
        var maxDuration = settingsOptions.Value.MaxBookingDurationHours;

        RuleFor(x => x.RoomId)
            .GreaterThan(0).WithMessage("Вкажіть коректний ID залу.");

        RuleFor(x => x.StartDate)
            .GreaterThan(DateTime.Now).WithMessage("Дата початку не може бути в минулому.");

        RuleFor(x => x.DurationInHours)
            .InclusiveBetween(1, maxDuration)
            .WithMessage($"Тривалість бронювання має бути від 1 до {maxDuration} годин (згідно з конфігурацією).");
    }
}