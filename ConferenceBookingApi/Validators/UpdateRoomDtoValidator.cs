using ConferenceBookingApi.DTOs;
using FluentValidation;

namespace ConferenceBookingApi.Validators;

public class UpdateRoomDtoValidator : AbstractValidator<UpdateRoomDto>
{
    public UpdateRoomDtoValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Назва залу є обов'язковою.")
            .Length(3, 100).WithMessage("Назва залу повинна бути від 3 до 100 символів.");

        RuleFor(x => x.Capacity)
            .InclusiveBetween(1, 500).WithMessage("Місткість залу має бути від 1 до 500 осіб.");

        RuleFor(x => x.BasePricePerHour)
            .GreaterThan(0).WithMessage("Базова ціна повинна бути більшою за 0.");
    }
}