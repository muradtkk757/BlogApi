namespace BlogApi.DTOs;

public sealed record CreateTagRequest(string Name);

public sealed record TagResponse(
    Guid Id,
    string Name,
    string Slug,
    int PostsCount,
    DateTime CreatedAtUtc);
