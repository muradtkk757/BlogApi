namespace BlogApi.DTOs;

public sealed record CreateUserRequest(
    string Username,
    string Email,
    string DisplayName,
    string? Bio = null);

public sealed record UpdateUserRequest(
    string DisplayName,
    string? Bio = null);

public sealed record UserSummaryResponse(
    Guid Id,
    string Username,
    string DisplayName);

public sealed record UserResponse(
    Guid Id,
    string Username,
    string Email,
    string DisplayName,
    string? Bio,
    int PostsCount,
    int CommentsCount,
    DateTime CreatedAtUtc,
    DateTime UpdatedAtUtc);
