using BlogApi.Models;
using BlogApi.Utils;
using Microsoft.EntityFrameworkCore;

namespace BlogApi.Data;

/// <summary>
/// Seeds realistic sample data (users, tags, posts, and comments) when the database has no users yet.
/// </summary>
public static class DbSeeder
{
    public static async Task SeedAsync(AppDbContext dbContext, CancellationToken cancellationToken = default)
    {
        if (await dbContext.Users.AnyAsync(cancellationToken))
        {
            return;
        }

        var now = DateTime.UtcNow;

        var ada = new User
        {
            Id = Guid.NewGuid(),
            Username = "ada_lovelace",
            Email = "ada@example.com",
            DisplayName = "Ada Lovelace",
            Bio = "Backend architect exploring relational data modeling and API design.",
            CreatedAtUtc = now.AddDays(-10),
            UpdatedAtUtc = now.AddDays(-10)
        };

        var linus = new User
        {
            Id = Guid.NewGuid(),
            Username = "linus_torvalds",
            Email = "linus@example.com",
            DisplayName = "Linus Torvalds",
            Bio = "Systems engineer focused on reliability, clarity, and performance.",
            CreatedAtUtc = now.AddDays(-8),
            UpdatedAtUtc = now.AddDays(-8)
        };

        var grace = new User
        {
            Id = Guid.NewGuid(),
            Username = "grace_hopper",
            Email = "grace@example.com",
            DisplayName = "Grace Hopper",
            Bio = "Compiler pioneer and advocate for clean, maintainable software.",
            CreatedAtUtc = now.AddDays(-6),
            UpdatedAtUtc = now.AddDays(-6)
        };

        var tagNames = new[] { "dotnet", "postgresql", "ef core", "validation", "backend" };
        var tagSlugs = tagNames.Select(SlugHelper.Generate).ToList();

        var existingTags = await dbContext.Tags
            .Where(t => tagSlugs.Contains(t.Slug))
            .ToListAsync(cancellationToken);

        var tagBySlug = existingTags.ToDictionary(t => t.Slug, StringComparer.OrdinalIgnoreCase);

        foreach (var name in tagNames)
        {
            var slug = SlugHelper.Generate(name);
            if (tagBySlug.ContainsKey(slug))
            {
                continue;
            }

            var tag = new Tag
            {
                Id = Guid.NewGuid(),
                Name = name,
                Slug = slug,
                CreatedAtUtc = now.AddDays(-10)
            };
            dbContext.Tags.Add(tag);
            tagBySlug[slug] = tag;
        }

        Tag GetTag(string name) => tagBySlug[SlugHelper.Generate(name)];

        var post1 = new Post
        {
            Id = Guid.NewGuid(),
            AuthorId = ada.Id,
            Title = "Modeling One-to-Many and Many-to-Many Relations in EF Core",
            Slug = "modeling-one-to-many-and-many-to-many-relations-in-ef-core",
            Content = "A practical walkthrough of designing Users, Posts, Comments, and join-table Tags with explicit PostgreSQL constraints and cascade deletes.",
            Status = PostStatus.Published,
            PublishedAtUtc = now.AddDays(-5),
            CreatedAtUtc = now.AddDays(-5),
            UpdatedAtUtc = now.AddDays(-5)
        };
        post1.PostTags.Add(new PostTag { PostId = post1.Id, TagId = GetTag("dotnet").Id });
        post1.PostTags.Add(new PostTag { PostId = post1.Id, TagId = GetTag("ef core").Id });
        post1.PostTags.Add(new PostTag { PostId = post1.Id, TagId = GetTag("postgresql").Id });

        var post2 = new Post
        {
            Id = Guid.NewGuid(),
            AuthorId = linus.Id,
            Title = "Why Input Validation Belongs at the API Boundary",
            Slug = "why-input-validation-belongs-at-the-api-boundary",
            Content = "Using FluentValidation with RFC 7807 ValidationProblemDetails ensures every malformed request returns clear, consistent field errors before hitting the database.",
            Status = PostStatus.Published,
            PublishedAtUtc = now.AddDays(-3),
            CreatedAtUtc = now.AddDays(-3),
            UpdatedAtUtc = now.AddDays(-3)
        };
        post2.PostTags.Add(new PostTag { PostId = post2.Id, TagId = GetTag("validation").Id });
        post2.PostTags.Add(new PostTag { PostId = post2.Id, TagId = GetTag("backend").Id });

        var post3 = new Post
        {
            Id = Guid.NewGuid(),
            AuthorId = grace.Id,
            Title = "PostgreSQL Indexing Tips for Filtered List Endpoints",
            Slug = "postgresql-indexing-tips-for-filtered-list-endpoints",
            Content = "When paginating and filtering posts by author, status, or tag slug, proper foreign key and unique indexes keep query latency predictable as data grows.",
            Status = PostStatus.Published,
            PublishedAtUtc = now.AddDays(-2),
            CreatedAtUtc = now.AddDays(-2),
            UpdatedAtUtc = now.AddDays(-2)
        };
        post3.PostTags.Add(new PostTag { PostId = post3.Id, TagId = GetTag("postgresql").Id });
        post3.PostTags.Add(new PostTag { PostId = post3.Id, TagId = GetTag("backend").Id });

        var post4 = new Post
        {
            Id = Guid.NewGuid(),
            AuthorId = ada.Id,
            Title = "Upcoming Guide: Global Exception Handling Patterns",
            Slug = "upcoming-guide-global-exception-handling-patterns",
            Content = "Draft notes on mapping domain exceptions cleanly to HTTP 400, 404, and 409 ProblemDetails responses with trace identifiers.",
            Status = PostStatus.Draft,
            PublishedAtUtc = null,
            CreatedAtUtc = now.AddDays(-1),
            UpdatedAtUtc = now.AddDays(-1)
        };
        post4.PostTags.Add(new PostTag { PostId = post4.Id, TagId = GetTag("dotnet").Id });

        var comments = new[]
        {
            new Comment
            {
                Id = Guid.NewGuid(),
                PostId = post1.Id,
                AuthorId = grace.Id,
                Body = "Clean explanation! Explicit snake_case column mapping makes inspecting Postgres tables effortless.",
                CreatedAtUtc = now.AddDays(-4),
                UpdatedAtUtc = now.AddDays(-4)
            },
            new Comment
            {
                Id = Guid.NewGuid(),
                PostId = post1.Id,
                AuthorId = linus.Id,
                Body = "Good reminder to keep cascade deletes intentional and verified with integration tests.",
                CreatedAtUtc = now.AddDays(-4).AddHours(3),
                UpdatedAtUtc = now.AddDays(-4).AddHours(3)
            },
            new Comment
            {
                Id = Guid.NewGuid(),
                PostId = post2.Id,
                AuthorId = ada.Id,
                Body = "Consistent ValidationProblemDetails payloads make frontend and Postman debugging so much faster.",
                CreatedAtUtc = now.AddDays(-2).AddHours(5),
                UpdatedAtUtc = now.AddDays(-2).AddHours(5)
            },
            new Comment
            {
                Id = Guid.NewGuid(),
                PostId = post3.Id,
                AuthorId = linus.Id,
                Body = "Don't forget to index foreign keys explicitly in schemas that filter frequently by parent ID.",
                CreatedAtUtc = now.AddDays(-1).AddHours(4),
                UpdatedAtUtc = now.AddDays(-1).AddHours(4)
            },
            new Comment
            {
                Id = Guid.NewGuid(),
                PostId = post3.Id,
                AuthorId = ada.Id,
                Body = "Great point — indexing author_id, post_id, and slug makes a clear difference.",
                CreatedAtUtc = now.AddHours(-12),
                UpdatedAtUtc = now.AddHours(-12)
            }
        };

        dbContext.Users.AddRange(ada, linus, grace);
        dbContext.Posts.AddRange(post1, post2, post3, post4);
        dbContext.Comments.AddRange(comments);

        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
