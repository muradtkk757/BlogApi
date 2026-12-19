using BlogApi.Models;
using Microsoft.EntityFrameworkCore;

namespace BlogApi.Data;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<Post> Posts => Set<Post>();
    public DbSet<Comment> Comments => Set<Comment>();
    public DbSet<Tag> Tags => Set<Tag>();
    public DbSet<PostTag> PostTags => Set<PostTag>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<User>(entity =>
        {
            entity.ToTable("users");
            entity.HasKey(u => u.Id);

            entity.Property(u => u.Id).HasColumnName("id");
            entity.Property(u => u.Username).HasColumnName("username").HasMaxLength(30).IsRequired();
            entity.Property(u => u.Email).HasColumnName("email").HasMaxLength(255).IsRequired();
            entity.Property(u => u.DisplayName).HasColumnName("display_name").HasMaxLength(100).IsRequired();
            entity.Property(u => u.Bio).HasColumnName("bio").HasMaxLength(500);
            entity.Property(u => u.CreatedAtUtc).HasColumnName("created_at_utc").IsRequired();
            entity.Property(u => u.UpdatedAtUtc).HasColumnName("updated_at_utc").IsRequired();

            entity.HasIndex(u => u.Username).IsUnique().HasDatabaseName("ix_users_username");
            entity.HasIndex(u => u.Email).IsUnique().HasDatabaseName("ix_users_email");
        });

        modelBuilder.Entity<Post>(entity =>
        {
            entity.ToTable("posts");
            entity.HasKey(p => p.Id);

            entity.Property(p => p.Id).HasColumnName("id");
            entity.Property(p => p.AuthorId).HasColumnName("author_id").IsRequired();
            entity.Property(p => p.Title).HasColumnName("title").HasMaxLength(150).IsRequired();
            entity.Property(p => p.Slug).HasColumnName("slug").HasMaxLength(200).IsRequired();
            entity.Property(p => p.Content).HasColumnName("content").IsRequired();
            entity.Property(p => p.Status)
                .HasColumnName("status")
                .HasConversion<string>()
                .HasMaxLength(20)
                .IsRequired();
            entity.Property(p => p.PublishedAtUtc).HasColumnName("published_at_utc");
            entity.Property(p => p.CreatedAtUtc).HasColumnName("created_at_utc").IsRequired();
            entity.Property(p => p.UpdatedAtUtc).HasColumnName("updated_at_utc").IsRequired();

            entity.HasIndex(p => p.Slug).IsUnique().HasDatabaseName("ix_posts_slug");
            entity.HasIndex(p => p.AuthorId).HasDatabaseName("ix_posts_author_id");
            entity.HasIndex(p => p.Status).HasDatabaseName("ix_posts_status");

            entity.HasOne(p => p.Author)
                .WithMany(u => u.Posts)
                .HasForeignKey(p => p.AuthorId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Comment>(entity =>
        {
            entity.ToTable("comments");
            entity.HasKey(c => c.Id);

            entity.Property(c => c.Id).HasColumnName("id");
            entity.Property(c => c.PostId).HasColumnName("post_id").IsRequired();
            entity.Property(c => c.AuthorId).HasColumnName("author_id").IsRequired();
            entity.Property(c => c.Body).HasColumnName("body").HasMaxLength(2000).IsRequired();
            entity.Property(c => c.CreatedAtUtc).HasColumnName("created_at_utc").IsRequired();
            entity.Property(c => c.UpdatedAtUtc).HasColumnName("updated_at_utc").IsRequired();

            entity.HasIndex(c => c.PostId).HasDatabaseName("ix_comments_post_id");
            entity.HasIndex(c => c.AuthorId).HasDatabaseName("ix_comments_author_id");

            entity.HasOne(c => c.Post)
                .WithMany(p => p.Comments)
                .HasForeignKey(c => c.PostId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(c => c.Author)
                .WithMany(u => u.Comments)
                .HasForeignKey(c => c.AuthorId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Tag>(entity =>
        {
            entity.ToTable("tags");
            entity.HasKey(t => t.Id);

            entity.Property(t => t.Id).HasColumnName("id");
            entity.Property(t => t.Name).HasColumnName("name").HasMaxLength(30).IsRequired();
            entity.Property(t => t.Slug).HasColumnName("slug").HasMaxLength(40).IsRequired();
            entity.Property(t => t.CreatedAtUtc).HasColumnName("created_at_utc").IsRequired();

            entity.HasIndex(t => t.Name).IsUnique().HasDatabaseName("ix_tags_name");
            entity.HasIndex(t => t.Slug).IsUnique().HasDatabaseName("ix_tags_slug");
        });

        modelBuilder.Entity<PostTag>(entity =>
        {
            entity.ToTable("post_tags");
            entity.HasKey(pt => new { pt.PostId, pt.TagId });

            entity.Property(pt => pt.PostId).HasColumnName("post_id");
            entity.Property(pt => pt.TagId).HasColumnName("tag_id");

            entity.HasOne(pt => pt.Post)
                .WithMany(p => p.PostTags)
                .HasForeignKey(pt => pt.PostId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(pt => pt.Tag)
                .WithMany(t => t.PostTags)
                .HasForeignKey(pt => pt.TagId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }
}
