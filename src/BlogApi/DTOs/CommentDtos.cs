namespace BlogApi.DTOs;

public sealed record CreateCommentRequest(
    Guid AuthorId,
    string Body);

public sealed record UpdateCommentRequest(
    string Body);

public sealed record CommentResponse(
    Guid Id,
    Guid PostId,
    string Body,
    UserSummaryResponse Author,
    DateTime CreatedAtUtc,
    DateTime UpdatedAtUtc);
