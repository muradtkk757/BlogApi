using BlogApi.DTOs;
using FluentValidation;

namespace BlogApi.Validators;

public sealed class CreateTagRequestValidator : AbstractValidator<CreateTagRequest>
{
    public CreateTagRequestValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty()
            .Length(2, 30)
            .Matches("^[a-zA-Z0-9 _-]+$")
            .WithMessage("Tag name may only contain letters, numbers, spaces, underscores, and hyphens.");
    }
}
