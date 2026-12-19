using BlogApi.Data;
using BlogApi.DTOs;
using BlogApi.Exceptions;
using BlogApi.Models;
using BlogApi.Utils;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace BlogApi.Services;

public sealed class TagService(AppDbContext dbContext) : ITagService
{
    public async Task<TagResponse> CreateAsync(
        CreateTagRequest request,
        CancellationToken cancellationToken = default)
    {
        var name = request.Name.Trim().ToLowerInvariant();
        var slug = SlugHelper.Generate(name);

        var exists = await dbContext.Tags
            .AsNoTracking()
            .AnyAsync(t => t.Slug == slug || t.Name == name, cancellationToken);

        if (exists)
        {
            throw new ConflictException($"A tag with name '{name}' already exists.");
        }

        var tag = new Tag
        {
            Id = Guid.NewGuid(),
            Name = name,
            Slug = slug,
            CreatedAtUtc = DateTime.UtcNow
        };

        dbContext.Tags.Add(tag);

        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (IsUniqueViolation(ex))
        {
            throw new ConflictException($"A tag with name '{name}' already exists.");
        }

        return new TagResponse(tag.Id, tag.Name, tag.Slug, PostsCount: 0, tag.CreatedAtUtc);
    }

    public async Task<IReadOnlyList<TagResponse>> GetAllAsync(CancellationToken cancellationToken = default) =>
        await dbContext.Tags
            .AsNoTracking()
            .OrderBy(t => t.Name)
            .Select(t => new TagResponse(t.Id, t.Name, t.Slug, t.PostTags.Count, t.CreatedAtUtc))
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<PostSummaryResponse>> GetPostsByTagSlugAsync(
        string slug,
        CancellationToken cancellationToken = default)
    {
        var normalizedSlug = SlugHelper.Generate(slug);

        var tagExists = await dbContext.Tags
            .AsNoTracking()
            .AnyAsync(t => t.Slug == normalizedSlug, cancellationToken);

        if (!tagExists)
        {
            throw new NotFoundException($"Tag with slug '{slug}' was not found.");
        }

        var posts = await dbContext.Posts
            .AsNoTracking()
            .Where(p => p.PostTags.Any(pt => pt.Tag.Slug == normalizedSlug))
            .Include(p => p.Author)
            .Include(p => p.PostTags).ThenInclude(pt => pt.Tag)
            .Include(p => p.Comments)
            .OrderByDescending(p => p.CreatedAtUtc)
            .ToListAsync(cancellationToken);

        return posts.Select(PostService.ToSummaryResponse).ToList();
    }

    private static bool IsUniqueViolation(DbUpdateException exception) =>
        exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation };
}
