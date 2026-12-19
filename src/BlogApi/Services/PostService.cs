using BlogApi.Data;
using BlogApi.DTOs;
using BlogApi.Exceptions;
using BlogApi.Models;
using BlogApi.Utils;
using Microsoft.EntityFrameworkCore;

namespace BlogApi.Services;

public sealed class PostService(AppDbContext dbContext) : IPostService
{
    public async Task<PostDetailResponse> CreateAsync(
        CreatePostRequest request,
        CancellationToken cancellationToken = default)
    {
        var author = await dbContext.Users
            .SingleOrDefaultAsync(u => u.Id == request.AuthorId, cancellationToken)
            ?? throw new NotFoundException($"Author with ID '{request.AuthorId}' was not found.");

        var now = DateTime.UtcNow;
        var slug = await EnsureUniqueSlugAsync(SlugHelper.Generate(request.Title), cancellationToken);
        var tags = await ResolveOrCreateTagsAsync(request.Tags, now, cancellationToken);

        var post = new Post
        {
            Id = Guid.NewGuid(),
            AuthorId = author.Id,
            Author = author,
            Title = request.Title.Trim(),
            Slug = slug,
            Content = request.Content.Trim(),
            Status = request.Status,
            PublishedAtUtc = request.Status == PostStatus.Published ? now : null,
            CreatedAtUtc = now,
            UpdatedAtUtc = now
        };

        foreach (var tag in tags)
        {
            post.PostTags.Add(new PostTag { PostId = post.Id, TagId = tag.Id, Tag = tag });
        }

        dbContext.Posts.Add(post);
        await dbContext.SaveChangesAsync(cancellationToken);

        return ToDetailResponse(post);
    }

    public async Task<PagedResponse<PostSummaryResponse>> GetAllAsync(
        PostQueryParameters query,
        CancellationToken cancellationToken = default)
    {
        var postsQuery = dbContext.Posts
            .AsNoTracking()
            .Include(p => p.Author)
            .Include(p => p.PostTags).ThenInclude(pt => pt.Tag)
            .Include(p => p.Comments)
            .AsQueryable();

        if (query.AuthorId.HasValue)
        {
            postsQuery = postsQuery.Where(p => p.AuthorId == query.AuthorId.Value);
        }

        if (query.Status.HasValue)
        {
            postsQuery = postsQuery.Where(p => p.Status == query.Status.Value);
        }

        if (!string.IsNullOrWhiteSpace(query.Tag))
        {
            var normalizedTag = SlugHelper.Generate(query.Tag);
            var lowerTag = query.Tag.Trim().ToLowerInvariant();
            postsQuery = postsQuery.Where(p =>
                p.PostTags.Any(pt => pt.Tag.Slug == normalizedTag || pt.Tag.Name.ToLower() == lowerTag));
        }

        var totalCount = await postsQuery.CountAsync(cancellationToken);
        var totalPages = totalCount == 0 ? 0 : (int)Math.Ceiling(totalCount / (double)query.PageSize);

        var items = await postsQuery
            .OrderByDescending(p => p.CreatedAtUtc)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToListAsync(cancellationToken);

        return new PagedResponse<PostSummaryResponse>(
            items.Select(ToSummaryResponse).ToList(),
            query.Page,
            query.PageSize,
            totalCount,
            totalPages);
    }

    public async Task<PostDetailResponse> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var post = await dbContext.Posts
            .AsNoTracking()
            .Include(p => p.Author)
            .Include(p => p.PostTags).ThenInclude(pt => pt.Tag)
            .Include(p => p.Comments).ThenInclude(c => c.Author)
            .SingleOrDefaultAsync(p => p.Id == id, cancellationToken)
            ?? throw new NotFoundException($"Post with ID '{id}' was not found.");

        return ToDetailResponse(post);
    }

    public async Task<PostDetailResponse> UpdateAsync(
        Guid id,
        UpdatePostRequest request,
        CancellationToken cancellationToken = default)
    {
        var post = await dbContext.Posts
            .Include(p => p.Author)
            .Include(p => p.PostTags).ThenInclude(pt => pt.Tag)
            .Include(p => p.Comments).ThenInclude(c => c.Author)
            .SingleOrDefaultAsync(p => p.Id == id, cancellationToken)
            ?? throw new NotFoundException($"Post with ID '{id}' was not found.");

        var now = DateTime.UtcNow;
        var previousStatus = post.Status;

        post.Title = request.Title.Trim();
        post.Content = request.Content.Trim();
        post.Status = request.Status;
        post.UpdatedAtUtc = now;

        if (previousStatus == PostStatus.Draft && request.Status == PostStatus.Published)
        {
            post.PublishedAtUtc = now;
        }
        else if (request.Status == PostStatus.Draft)
        {
            post.PublishedAtUtc = null;
        }

        if (request.Tags is not null)
        {
            var resolvedTags = await ResolveOrCreateTagsAsync(request.Tags, now, cancellationToken);
            var existingPostTags = post.PostTags.ToList();
            var targetTagIds = resolvedTags.Select(t => t.Id).ToHashSet();

            foreach (var obsolete in existingPostTags.Where(pt => !targetTagIds.Contains(pt.TagId)))
            {
                dbContext.PostTags.Remove(obsolete);
                post.PostTags.Remove(obsolete);
            }

            var currentTagIds = post.PostTags.Select(pt => pt.TagId).ToHashSet();
            foreach (var tag in resolvedTags.Where(t => !currentTagIds.Contains(t.Id)))
            {
                var link = new PostTag { PostId = post.Id, TagId = tag.Id, Tag = tag };
                post.PostTags.Add(link);
                dbContext.PostTags.Add(link);
            }
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        return ToDetailResponse(post);
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var post = await dbContext.Posts
            .SingleOrDefaultAsync(p => p.Id == id, cancellationToken)
            ?? throw new NotFoundException($"Post with ID '{id}' was not found.");

        dbContext.Posts.Remove(post);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private async Task<string> EnsureUniqueSlugAsync(string baseSlug, CancellationToken cancellationToken)
    {
        var exists = await dbContext.Posts
            .AsNoTracking()
            .AnyAsync(p => p.Slug == baseSlug, cancellationToken);

        if (!exists)
        {
            return baseSlug;
        }

        return SlugHelper.WithShortSuffix(baseSlug);
    }

    private async Task<List<Tag>> ResolveOrCreateTagsAsync(
        IReadOnlyList<string>? rawTags,
        DateTime now,
        CancellationToken cancellationToken)
    {
        if (rawTags is null || rawTags.Count == 0)
        {
            return [];
        }

        var normalizedPairs = rawTags
            .Select(t => t.Trim())
            .Where(t => t.Length > 0)
            .Select(name => (Name: name.ToLowerInvariant(), Slug: SlugHelper.Generate(name)))
            .DistinctBy(p => p.Slug)
            .ToList();

        var slugs = normalizedPairs.Select(p => p.Slug).ToList();
        var existingTags = await dbContext.Tags
            .Where(t => slugs.Contains(t.Slug))
            .ToListAsync(cancellationToken);

        var tagBySlug = existingTags.ToDictionary(t => t.Slug, StringComparer.OrdinalIgnoreCase);
        var result = new List<Tag>();

        foreach (var (name, slug) in normalizedPairs)
        {
            if (tagBySlug.TryGetValue(slug, out var existing))
            {
                result.Add(existing);
                continue;
            }

            var newTag = new Tag
            {
                Id = Guid.NewGuid(),
                Name = name,
                Slug = slug,
                CreatedAtUtc = now
            };
            dbContext.Tags.Add(newTag);
            tagBySlug[slug] = newTag;
            result.Add(newTag);
        }

        return result;
    }

    internal static PostSummaryResponse ToSummaryResponse(Post post) =>
        new(
            post.Id,
            post.Title,
            post.Slug,
            post.Status,
            new UserSummaryResponse(post.Author.Id, post.Author.Username, post.Author.DisplayName),
            post.PostTags.Select(pt => pt.Tag.Name).OrderBy(n => n).ToList(),
            post.Comments.Count,
            post.PublishedAtUtc,
            post.CreatedAtUtc,
            post.UpdatedAtUtc);

    internal static PostDetailResponse ToDetailResponse(Post post) =>
        new(
            post.Id,
            post.Title,
            post.Slug,
            post.Content,
            post.Status,
            new UserSummaryResponse(post.Author.Id, post.Author.Username, post.Author.DisplayName),
            post.PostTags.Select(pt => pt.Tag.Name).OrderBy(n => n).ToList(),
            post.Comments
                .OrderBy(c => c.CreatedAtUtc)
                .Select(CommentService.ToResponse)
                .ToList(),
            post.PublishedAtUtc,
            post.CreatedAtUtc,
            post.UpdatedAtUtc);
}
