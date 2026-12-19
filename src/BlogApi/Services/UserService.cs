using BlogApi.Data;
using BlogApi.DTOs;
using BlogApi.Exceptions;
using BlogApi.Models;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace BlogApi.Services;

public sealed class UserService(AppDbContext dbContext) : IUserService
{
    public async Task<UserResponse> CreateAsync(
        CreateUserRequest request,
        CancellationToken cancellationToken = default)
    {
        var normalizedUsername = request.Username.Trim().ToLowerInvariant();
        var normalizedEmail = request.Email.Trim().ToLowerInvariant();

        var exists = await dbContext.Users
            .AsNoTracking()
            .AnyAsync(u => u.Username == normalizedUsername || u.Email == normalizedEmail, cancellationToken);

        if (exists)
        {
            throw new ConflictException("A user with this username or email already exists.");
        }

        var now = DateTime.UtcNow;
        var user = new User
        {
            Id = Guid.NewGuid(),
            Username = normalizedUsername,
            Email = normalizedEmail,
            DisplayName = request.DisplayName.Trim(),
            Bio = string.IsNullOrWhiteSpace(request.Bio) ? null : request.Bio.Trim(),
            CreatedAtUtc = now,
            UpdatedAtUtc = now
        };

        dbContext.Users.Add(user);

        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (IsUniqueViolation(ex))
        {
            throw new ConflictException("A user with this username or email already exists.");
        }

        return new UserResponse(
            user.Id,
            user.Username,
            user.Email,
            user.DisplayName,
            user.Bio,
            PostsCount: 0,
            CommentsCount: 0,
            user.CreatedAtUtc,
            user.UpdatedAtUtc);
    }

    public async Task<IReadOnlyList<UserResponse>> GetAllAsync(CancellationToken cancellationToken = default) =>
        await dbContext.Users
            .AsNoTracking()
            .OrderBy(u => u.Username)
            .Select(u => new UserResponse(
                u.Id,
                u.Username,
                u.Email,
                u.DisplayName,
                u.Bio,
                u.Posts.Count,
                u.Comments.Count,
                u.CreatedAtUtc,
                u.UpdatedAtUtc))
            .ToListAsync(cancellationToken);

    public async Task<UserResponse> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        await dbContext.Users
            .AsNoTracking()
            .Where(u => u.Id == id)
            .Select(u => new UserResponse(
                u.Id,
                u.Username,
                u.Email,
                u.DisplayName,
                u.Bio,
                u.Posts.Count,
                u.Comments.Count,
                u.CreatedAtUtc,
                u.UpdatedAtUtc))
            .SingleOrDefaultAsync(cancellationToken)
            ?? throw new NotFoundException($"User with ID '{id}' was not found.");

    public async Task<UserResponse> UpdateAsync(
        Guid id,
        UpdateUserRequest request,
        CancellationToken cancellationToken = default)
    {
        var user = await dbContext.Users
            .Include(u => u.Posts)
            .Include(u => u.Comments)
            .SingleOrDefaultAsync(u => u.Id == id, cancellationToken)
            ?? throw new NotFoundException($"User with ID '{id}' was not found.");

        user.DisplayName = request.DisplayName.Trim();
        user.Bio = string.IsNullOrWhiteSpace(request.Bio) ? null : request.Bio.Trim();
        user.UpdatedAtUtc = DateTime.UtcNow;

        await dbContext.SaveChangesAsync(cancellationToken);

        return new UserResponse(
            user.Id,
            user.Username,
            user.Email,
            user.DisplayName,
            user.Bio,
            user.Posts.Count,
            user.Comments.Count,
            user.CreatedAtUtc,
            user.UpdatedAtUtc);
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var query = dbContext.Users.AsQueryable();

        // EF Core InMemory does not enforce database-level ON DELETE CASCADE for untracked dependents.
        if (!dbContext.Database.IsRelational())
        {
            query = query
                .Include(u => u.Posts)
                    .ThenInclude(p => p.Comments)
                .Include(u => u.Comments);
        }

        var user = await query
            .SingleOrDefaultAsync(u => u.Id == id, cancellationToken)
            ?? throw new NotFoundException($"User with ID '{id}' was not found.");

        dbContext.Users.Remove(user);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<PostSummaryResponse>> GetPostsByUserAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var exists = await dbContext.Users
            .AsNoTracking()
            .AnyAsync(u => u.Id == userId, cancellationToken);

        if (!exists)
        {
            throw new NotFoundException($"User with ID '{userId}' was not found.");
        }

        var posts = await dbContext.Posts
            .AsNoTracking()
            .Where(p => p.AuthorId == userId)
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
