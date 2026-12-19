using BlogApi.DTOs;

namespace BlogApi.Services;

public interface ICommentService
{
    Task<CommentResponse> CreateAsync(Guid postId, CreateCommentRequest request, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<CommentResponse>> GetByPostIdAsync(Guid postId, CancellationToken cancellationToken = default);
    Task<CommentResponse> UpdateAsync(Guid commentId, UpdateCommentRequest request, CancellationToken cancellationToken = default);
    Task DeleteAsync(Guid commentId, CancellationToken cancellationToken = default);
}
