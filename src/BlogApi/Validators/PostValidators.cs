using BlogApi.DTOs;
using FluentValidation;

namespace BlogApi.Validators;

public sealed class CreatePostRequestValidator : AbstractValidator<CreatePostRequest>
{
    public CreatePostRequestValidator()
    {
        RuleFor(x => x.AuthorId)
            .NotEmpty();

        RuleFor(x => x.Title)
            .NotEmpty()
            .Length(5, 150);

        RuleFor(x => x.Content)
            .NotEmpty()
            .Length(10, 10000);

        RuleFor(x => x.Status)
            .IsInEnum();

        RuleFor(x => x.Tags)
            .Must(tags => tags is null || tags.Count <= 5)
            .WithMessage("A post may have at most 5 tags.");

        RuleForEach(x => x.Tags)
            .NotEmpty()
            .Length(2, 30)
            .Matches("^[a-zA-Z0-9 _-]+$")
            .WithMessage("Tags may only contain letters, numbers, spaces, underscores, and hyphens.");
    }
}

public sealed class UpdatePostRequestValidator : AbstractValidator<UpdatePostRequest>
{
    public UpdatePostRequestValidator()
    {
        RuleFor(x => x.Title)
            .NotEmpty()
            .Length(5, 150);

        RuleFor(x => x.Content)
            .NotEmpty()
            .Length(10, 10000);

        RuleFor(x => x.Status)
            .IsInEnum();

        RuleFor(x => x.Tags)
            .Must(tags => tags is null || tags.Count <= 5)
            .WithMessage("A post may have at most 5 tags.");

        RuleForEach(x => x.Tags)
            .NotEmpty()
            .Length(2, 30)
            .Matches("^[a-zA-Z0-9 _-]+$")
            .WithMessage("Tags may only contain letters, numbers, spaces, underscores, and hyphens.");
    }
}

public sealed class PostQueryParametersValidator : AbstractValidator<PostQueryParameters>
{
    public PostQueryParametersValidator()
    {
        RuleFor(x => x.Page)
            .InclusiveBetween(1, 10000);

        RuleFor(x => x.PageSize)
            .InclusiveBetween(1, 50);

        RuleFor(x => x.Status)
            .IsInEnum()
            .When(x => x.Status.HasValue);
    }
}
