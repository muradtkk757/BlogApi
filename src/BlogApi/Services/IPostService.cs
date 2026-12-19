using BlogApi.DTOs;

namespace BlogApi.Services;

public interface IPostService
{
    Task<PostDetailResponse> CreateAsync(CreatePostRequest request, CancellationToken cancellationToken = default);
    Task<PagedResponse<PostSummaryResponse>> GetAllAsync(PostQueryParameters query, CancellationToken cancellationToken = default);
    Task<PostDetailResponse> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<PostDetailResponse> UpdateAsync(Guid id, UpdatePostRequest request, CancellationToken cancellationToken = default);
    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}
