using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using BlogApi.DTOs;
using BlogApi.Models;
using Microsoft.AspNetCore.Mvc;

namespace BlogApi.Tests;

public sealed class BlogApiTests(CustomWebApplicationFactory factory) : IClassFixture<CustomWebApplicationFactory>
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly HttpClient _client = factory.CreateClient();

    private static string UniqueSuffix() => Guid.NewGuid().ToString("N")[..8];

    private async Task<UserResponse> CreateUserAsync(string? username = null, string? email = null, string displayName = "Test Author")
    {
        var suffix = UniqueSuffix();
        var request = new CreateUserRequest(
            Username: username ?? $"user_{suffix}",
            Email: email ?? $"user_{suffix}@example.com",
            DisplayName: displayName,
            Bio: "Backend engineer");

        var response = await _client.PostAsJsonAsync("/api/users", request, JsonOptions);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var user = await response.Content.ReadFromJsonAsync<UserResponse>(JsonOptions);
        Assert.NotNull(user);
        return user;
    }

    private async Task<PostDetailResponse> CreatePostAsync(
        Guid authorId,
        string? title = null,
        PostStatus status = PostStatus.Published,
        IReadOnlyList<string>? tags = null)
    {
        var request = new CreatePostRequest(
            AuthorId: authorId,
            Title: title ?? $"Relational API Guide {UniqueSuffix()}",
            Content: "This is detailed content covering EF Core relationships and validation.",
            Status: status,
            Tags: tags);

        var response = await _client.PostAsJsonAsync("/api/posts", request, JsonOptions);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var post = await response.Content.ReadFromJsonAsync<PostDetailResponse>(JsonOptions);
        Assert.NotNull(post);
        return post;
    }

    [Fact]
    public async Task Health_ReturnsOk()
    {
        var response = await _client.GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var payload = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Healthy", payload.GetProperty("status").GetString());
    }

    [Fact]
    public async Task DocsEndpoints_OpenApiSwaggerAndScalar_ReturnOk()
    {
        var openApiResponse = await _client.GetAsync("/openapi/v1.json");
        Assert.Equal(HttpStatusCode.OK, openApiResponse.StatusCode);
        var openApiJson = await openApiResponse.Content.ReadAsStringAsync();
        Assert.Contains("Relational Blog API", openApiJson, StringComparison.Ordinal);

        var swaggerResponse = await _client.GetAsync("/swagger/index.html");
        Assert.Equal(HttpStatusCode.OK, swaggerResponse.StatusCode);

        var scalarResponse = await _client.GetAsync("/scalar/v1");
        Assert.Equal(HttpStatusCode.OK, scalarResponse.StatusCode);
    }

    [Fact]
    public async Task CreateUser_WithValidData_ReturnsCreated()
    {
        var suffix = UniqueSuffix();
        var request = new CreateUserRequest(
            Username: $"Ada_{suffix}",
            Email: $"ADA_{suffix}@Example.com",
            DisplayName: "Ada Lovelace",
            Bio: "First programmer");

        var response = await _client.PostAsJsonAsync("/api/users", request, JsonOptions);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var user = await response.Content.ReadFromJsonAsync<UserResponse>(JsonOptions);
        Assert.NotNull(user);
        Assert.Equal($"ada_{suffix}", user.Username);
        Assert.Equal($"ada_{suffix}@example.com", user.Email);
        Assert.Equal("Ada Lovelace", user.DisplayName);
        Assert.Equal(0, user.PostsCount);
        Assert.Equal(0, user.CommentsCount);
    }

    [Fact]
    public async Task CreateUser_WithInvalidInput_ReturnsValidationProblemDetails()
    {
        var invalidRequest = new CreateUserRequest(
            Username: "a!",
            Email: "not-an-email",
            DisplayName: "X");

        var response = await _client.PostAsJsonAsync("/api/users", invalidRequest, JsonOptions);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);

        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>(JsonOptions);
        Assert.NotNull(problem);
        Assert.Equal(400, problem.Status);
        Assert.True(problem.Errors.ContainsKey("Username"));
        Assert.True(problem.Errors.ContainsKey("Email"));
        Assert.True(problem.Errors.ContainsKey("DisplayName"));
    }

    [Fact]
    public async Task CreateUser_WithDuplicateEmailOrUsername_ReturnsConflict()
    {
        var existing = await CreateUserAsync();

        var dupUsernameResponse = await _client.PostAsJsonAsync("/api/users", new CreateUserRequest(
            Username: existing.Username.ToUpperInvariant(),
            Email: $"other_{UniqueSuffix()}@example.com",
            DisplayName: "Other User"), JsonOptions);
        Assert.Equal(HttpStatusCode.Conflict, dupUsernameResponse.StatusCode);

        var dupEmailResponse = await _client.PostAsJsonAsync("/api/users", new CreateUserRequest(
            Username: $"other_{UniqueSuffix()}",
            Email: existing.Email.ToUpperInvariant(),
            DisplayName: "Other User"), JsonOptions);
        Assert.Equal(HttpStatusCode.Conflict, dupEmailResponse.StatusCode);
    }

    [Fact]
    public async Task CreatePost_WithTagsAndValidAuthor_CreatesRelationalDataAndReturnsDetail()
    {
        var author = await CreateUserAsync(displayName: "Grace Hopper");
        var post = await CreatePostAsync(
            author.Id,
            title: $"DotNet Relationships {UniqueSuffix()}",
            status: PostStatus.Published,
            tags: ["DotNet", "PostgreSQL", "EF Core"]);

        Assert.Equal(author.Id, post.Author.Id);
        Assert.Equal("Grace Hopper", post.Author.DisplayName);
        Assert.Equal(PostStatus.Published, post.Status);
        Assert.NotNull(post.PublishedAtUtc);
        Assert.Equal(["dotnet", "ef core", "postgresql"], post.Tags);
        Assert.Empty(post.Comments);

        var userPostsResponse = await _client.GetAsync($"/api/users/{author.Id}/posts");
        Assert.Equal(HttpStatusCode.OK, userPostsResponse.StatusCode);
        var userPosts = await userPostsResponse.Content.ReadFromJsonAsync<List<PostSummaryResponse>>(JsonOptions);
        Assert.NotNull(userPosts);
        Assert.Single(userPosts);
        Assert.Equal(post.Id, userPosts[0].Id);
    }

    [Fact]
    public async Task CreatePost_WithMissingAuthor_ReturnsNotFound()
    {
        var request = new CreatePostRequest(
            AuthorId: Guid.NewGuid(),
            Title: "Orphan Post Title",
            Content: "This post references an author that does not exist.");

        var response = await _client.PostAsJsonAsync("/api/posts", request, JsonOptions);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task CreatePost_WithInvalidData_ReturnsValidationProblemDetails()
    {
        var request = new CreatePostRequest(
            AuthorId: Guid.Empty,
            Title: "Hi",
            Content: "Too short",
            Tags: ["a", "b2", "c3", "d4", "e5", "f6"]);

        var response = await _client.PostAsJsonAsync("/api/posts", request, JsonOptions);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>(JsonOptions);
        Assert.NotNull(problem);
        Assert.True(problem.Errors.ContainsKey("AuthorId"));
        Assert.True(problem.Errors.ContainsKey("Title"));
        Assert.True(problem.Errors.ContainsKey("Content"));
        Assert.True(problem.Errors.ContainsKey("Tags"));
    }

    [Fact]
    public async Task GetPosts_FiltersByAuthorTagAndStatus()
    {
        var author = await CreateUserAsync();
        var uniqueTag = $"filtertag-{UniqueSuffix()}";

        var publishedPost = await CreatePostAsync(author.Id, status: PostStatus.Published, tags: [uniqueTag]);
        await CreatePostAsync(author.Id, status: PostStatus.Draft, tags: [uniqueTag]);

        var response = await _client.GetAsync($"/api/posts?authorId={author.Id}&tag={uniqueTag}&status=Published&page=1&pageSize=10");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var paged = await response.Content.ReadFromJsonAsync<PagedResponse<PostSummaryResponse>>(JsonOptions);
        Assert.NotNull(paged);
        Assert.Equal(1, paged.TotalCount);
        Assert.Single(paged.Items);
        Assert.Equal(publishedPost.Id, paged.Items[0].Id);
    }

    [Fact]
    public async Task Comments_FullLifecycle_CreateListUpdateDelete_AndMissingPostReturnsNotFound()
    {
        var author = await CreateUserAsync();
        var commenter = await CreateUserAsync(displayName: "Commenter");
        var post = await CreatePostAsync(author.Id);

        var missingPostResponse = await _client.PostAsJsonAsync(
            $"/api/posts/{Guid.NewGuid()}/comments",
            new CreateCommentRequest(commenter.Id, "Hello world"),
            JsonOptions);
        Assert.Equal(HttpStatusCode.NotFound, missingPostResponse.StatusCode);

        var createResponse = await _client.PostAsJsonAsync(
            $"/api/posts/{post.Id}/comments",
            new CreateCommentRequest(commenter.Id, "Great explanation!"),
            JsonOptions);
        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);

        var created = await createResponse.Content.ReadFromJsonAsync<CommentResponse>(JsonOptions);
        Assert.NotNull(created);
        Assert.Equal(post.Id, created.PostId);
        Assert.Equal("Commenter", created.Author.DisplayName);

        var listResponse = await _client.GetAsync($"/api/posts/{post.Id}/comments");
        Assert.Equal(HttpStatusCode.OK, listResponse.StatusCode);
        var comments = await listResponse.Content.ReadFromJsonAsync<List<CommentResponse>>(JsonOptions);
        Assert.NotNull(comments);
        Assert.Single(comments);

        var updateResponse = await _client.PutAsJsonAsync(
            $"/api/comments/{created.Id}",
            new UpdateCommentRequest("Updated comment text!"),
            JsonOptions);
        Assert.Equal(HttpStatusCode.OK, updateResponse.StatusCode);
        var updated = await updateResponse.Content.ReadFromJsonAsync<CommentResponse>(JsonOptions);
        Assert.NotNull(updated);
        Assert.Equal("Updated comment text!", updated.Body);

        var deleteResponse = await _client.DeleteAsync($"/api/comments/{created.Id}");
        Assert.Equal(HttpStatusCode.NoContent, deleteResponse.StatusCode);

        var listAfterDelete = await _client.GetFromJsonAsync<List<CommentResponse>>($"/api/posts/{post.Id}/comments", JsonOptions);
        Assert.NotNull(listAfterDelete);
        Assert.Empty(listAfterDelete);
    }

    [Fact]
    public async Task GetPostDetail_IncludesAuthorTagsAndComments()
    {
        var author = await CreateUserAsync(displayName: "Post Author");
        var commenter = await CreateUserAsync(displayName: "Reader");
        var post = await CreatePostAsync(author.Id, tags: ["backend", "api"]);

        await _client.PostAsJsonAsync(
            $"/api/posts/{post.Id}/comments",
            new CreateCommentRequest(commenter.Id, "Nice post!"),
            JsonOptions);

        var detail = await _client.GetFromJsonAsync<PostDetailResponse>($"/api/posts/{post.Id}", JsonOptions);
        Assert.NotNull(detail);
        Assert.Equal("Post Author", detail.Author.DisplayName);
        Assert.Equal(["api", "backend"], detail.Tags);
        Assert.Single(detail.Comments);
        Assert.Equal("Reader", detail.Comments[0].Author.DisplayName);
    }

    [Fact]
    public async Task UpdatePost_ReplacesTagsCleanly()
    {
        var author = await CreateUserAsync();
        var post = await CreatePostAsync(author.Id, status: PostStatus.Draft, tags: ["oldtag", "shared"]);

        var updateResponse = await _client.PutAsJsonAsync(
            $"/api/posts/{post.Id}",
            new UpdatePostRequest(
                Title: "Updated Post Title",
                Content: "Updated content that satisfies minimum length validation rules.",
                Status: PostStatus.Published,
                Tags: ["shared", "newtag"]),
            JsonOptions);

        Assert.Equal(HttpStatusCode.OK, updateResponse.StatusCode);

        var updated = await updateResponse.Content.ReadFromJsonAsync<PostDetailResponse>(JsonOptions);
        Assert.NotNull(updated);
        Assert.Equal("Updated Post Title", updated.Title);
        Assert.Equal(PostStatus.Published, updated.Status);
        Assert.NotNull(updated.PublishedAtUtc);
        Assert.Equal(["newtag", "shared"], updated.Tags);
    }

    [Fact]
    public async Task DeleteUser_CascadesPostsAndComments()
    {
        var author = await CreateUserAsync();
        var post = await CreatePostAsync(author.Id);
        var commentResponse = await _client.PostAsJsonAsync(
            $"/api/posts/{post.Id}/comments",
            new CreateCommentRequest(author.Id, "Self comment"),
            JsonOptions);
        Assert.Equal(HttpStatusCode.Created, commentResponse.StatusCode);

        var deleteUserResponse = await _client.DeleteAsync($"/api/users/{author.Id}");
        Assert.Equal(HttpStatusCode.NoContent, deleteUserResponse.StatusCode);

        var getPostResponse = await _client.GetAsync($"/api/posts/{post.Id}");
        Assert.Equal(HttpStatusCode.NotFound, getPostResponse.StatusCode);

        var getCommentsResponse = await _client.GetAsync($"/api/posts/{post.Id}/comments");
        Assert.Equal(HttpStatusCode.NotFound, getCommentsResponse.StatusCode);
    }

    [Fact]
    public async Task Tags_CreateListAndGetPostsBySlug()
    {
        var uniqueName = $"tag {UniqueSuffix()}";
        var createTagResponse = await _client.PostAsJsonAsync("/api/tags", new CreateTagRequest(uniqueName), JsonOptions);
        Assert.Equal(HttpStatusCode.Created, createTagResponse.StatusCode);

        var createdTag = await createTagResponse.Content.ReadFromJsonAsync<TagResponse>(JsonOptions);
        Assert.NotNull(createdTag);

        var author = await CreateUserAsync();
        var post = await CreatePostAsync(author.Id, tags: [uniqueName]);

        var listResponse = await _client.GetFromJsonAsync<List<TagResponse>>("/api/tags", JsonOptions);
        Assert.NotNull(listResponse);
        Assert.Contains(listResponse, t => t.Slug == createdTag.Slug && t.PostsCount == 1);

        var postsByTag = await _client.GetFromJsonAsync<List<PostSummaryResponse>>(
            $"/api/tags/{createdTag.Slug}/posts",
            JsonOptions);
        Assert.NotNull(postsByTag);
        Assert.Single(postsByTag);
        Assert.Equal(post.Id, postsByTag[0].Id);
    }
}
