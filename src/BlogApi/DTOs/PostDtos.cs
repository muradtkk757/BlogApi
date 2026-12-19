using BlogApi.Models;

namespace BlogApi.DTOs;

public sealed record CreatePostRequest(
    Guid AuthorId,
    string Title,
    string Content,
    PostStatus Status = PostStatus.Draft,
    IReadOnlyList<string>? Tags = null);

public sealed record UpdatePostRequest(
    string Title,
    string Content,
    PostStatus Status,
    IReadOnlyList<string>? Tags = null);

public sealed class PostQueryParameters
{
    public Guid? AuthorId { get; set; }
    public string? Tag { get; set; }
    public PostStatus? Status { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
}

public sealed record PostSummaryResponse(
    Guid Id,
    string Title,
    string Slug,
    PostStatus Status,
    UserSummaryResponse Author,
    IReadOnlyList<string> Tags,
    int CommentsCount,
    DateTime? PublishedAtUtc,
    DateTime CreatedAtUtc,
    DateTime UpdatedAtUtc);

public sealed record PostDetailResponse(
    Guid Id,
    string Title,
    string Slug,
    string Content,
    PostStatus Status,
    UserSummaryResponse Author,
    IReadOnlyList<string> Tags,
    IReadOnlyList<CommentResponse> Comments,
    DateTime? PublishedAtUtc,
    DateTime CreatedAtUtc,
    DateTime UpdatedAtUtc);
