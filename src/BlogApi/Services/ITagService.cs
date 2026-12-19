using BlogApi.DTOs;

namespace BlogApi.Services;

public interface ITagService
{
    Task<TagResponse> CreateAsync(CreateTagRequest request, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<TagResponse>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<PostSummaryResponse>> GetPostsByTagSlugAsync(string slug, CancellationToken cancellationToken = default);
}
