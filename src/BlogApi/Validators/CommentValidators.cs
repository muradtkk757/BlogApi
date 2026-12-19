using BlogApi.DTOs;
using FluentValidation;

namespace BlogApi.Validators;

public sealed class CreateCommentRequestValidator : AbstractValidator<CreateCommentRequest>
{
    public CreateCommentRequestValidator()
    {
        RuleFor(x => x.AuthorId)
            .NotEmpty();

        RuleFor(x => x.Body)
            .NotEmpty()
            .Length(2, 2000);
    }
}

public sealed class UpdateCommentRequestValidator : AbstractValidator<UpdateCommentRequest>
{
    public UpdateCommentRequestValidator()
    {
        RuleFor(x => x.Body)
            .NotEmpty()
            .Length(2, 2000);
    }
}
