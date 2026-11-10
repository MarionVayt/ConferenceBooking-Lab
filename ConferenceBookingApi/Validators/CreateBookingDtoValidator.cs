using ConferenceBookingApi.DTOs;
using FluentValidation;

namespace ConferenceBookingApi.Validators;

public class CreateBookingDtoValidator : AbstractValidator<CreateBookingDto>
{
    public CreateBookingDtoValidator()
    {
        RuleFor(x => x.RoomId)
            .GreaterThan(0).WithMessage("Вкажіть коректний ID залу.");

        RuleFor(x => x.StartDate)
            .GreaterThan(DateTime.Now).WithMessage("Дата початку не може бути в минулому.");

        RuleFor(x => x.DurationInHours)
            .InclusiveBetween(1, 24).WithMessage("Тривалість бронювання має бути від 1 до 24 годин.");
    }
}