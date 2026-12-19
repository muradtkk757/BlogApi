using BlogApi.Data;
using BlogApi.DTOs;
using BlogApi.Exceptions;
using BlogApi.Models;
using Microsoft.EntityFrameworkCore;

namespace BlogApi.Services;

public sealed class CommentService(AppDbContext dbContext) : ICommentService
{
    public async Task<CommentResponse> CreateAsync(
        Guid postId,
        CreateCommentRequest request,
        CancellationToken cancellationToken = default)
    {
        var postExists = await dbContext.Posts
            .AsNoTracking()
            .AnyAsync(p => p.Id == postId, cancellationToken);

        if (!postExists)
        {
            throw new NotFoundException($"Post with ID '{postId}' was not found.");
        }

        var author = await dbContext.Users
            .SingleOrDefaultAsync(u => u.Id == request.AuthorId, cancellationToken)
            ?? throw new NotFoundException($"Author with ID '{request.AuthorId}' was not found.");

        var now = DateTime.UtcNow;
        var comment = new Comment
        {
            Id = Guid.NewGuid(),
            PostId = postId,
            AuthorId = author.Id,
            Author = author,
            Body = request.Body.Trim(),
            CreatedAtUtc = now,
            UpdatedAtUtc = now
        };

        dbContext.Comments.Add(comment);
        await dbContext.SaveChangesAsync(cancellationToken);

        return ToResponse(comment);
    }

    public async Task<IReadOnlyList<CommentResponse>> GetByPostIdAsync(
        Guid postId,
        CancellationToken cancellationToken = default)
    {
        var postExists = await dbContext.Posts
            .AsNoTracking()
            .AnyAsync(p => p.Id == postId, cancellationToken);

        if (!postExists)
        {
            throw new NotFoundException($"Post with ID '{postId}' was not found.");
        }

        var comments = await dbContext.Comments
            .AsNoTracking()
            .Where(c => c.PostId == postId)
            .Include(c => c.Author)
            .OrderBy(c => c.CreatedAtUtc)
            .ToListAsync(cancellationToken);

        return comments.Select(ToResponse).ToList();
    }

    public async Task<CommentResponse> UpdateAsync(
        Guid commentId,
        UpdateCommentRequest request,
        CancellationToken cancellationToken = default)
    {
        var comment = await dbContext.Comments
            .Include(c => c.Author)
            .SingleOrDefaultAsync(c => c.Id == commentId, cancellationToken)
            ?? throw new NotFoundException($"Comment with ID '{commentId}' was not found.");

        comment.Body = request.Body.Trim();
        comment.UpdatedAtUtc = DateTime.UtcNow;

        await dbContext.SaveChangesAsync(cancellationToken);

        return ToResponse(comment);
    }

    public async Task DeleteAsync(Guid commentId, CancellationToken cancellationToken = default)
    {
        var comment = await dbContext.Comments
            .SingleOrDefaultAsync(c => c.Id == commentId, cancellationToken)
            ?? throw new NotFoundException($"Comment with ID '{commentId}' was not found.");

        dbContext.Comments.Remove(comment);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    internal static CommentResponse ToResponse(Comment comment) =>
        new(
            comment.Id,
            comment.PostId,
            comment.Body,
            new UserSummaryResponse(comment.Author.Id, comment.Author.Username, comment.Author.DisplayName),
            comment.CreatedAtUtc,
            comment.UpdatedAtUtc);
}
