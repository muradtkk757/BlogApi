using BlogApi.DTOs;
using BlogApi.Services;
using Microsoft.AspNetCore.Mvc;

namespace BlogApi.Controllers;

/// <summary>
/// Manages tags and retrieves posts associated with a tag.
/// </summary>
[ApiController]
[Route("api/tags")]
[Produces("application/json")]
public sealed class TagsController(ITagService tagService) : ControllerBase
{
    [HttpPost]
    [ProducesResponseType(typeof(TagResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<TagResponse>> Create(
        [FromBody] CreateTagRequest request,
        CancellationToken cancellationToken)
    {
        var tag = await tagService.CreateAsync(request, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, tag);
    }

    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<TagResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<TagResponse>>> GetAll(CancellationToken cancellationToken)
    {
        var tags = await tagService.GetAllAsync(cancellationToken);
        return Ok(tags);
    }

    [HttpGet("{slug}/posts")]
    [ProducesResponseType(typeof(IReadOnlyList<PostSummaryResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IReadOnlyList<PostSummaryResponse>>> GetPostsByTagSlug(
        string slug,
        CancellationToken cancellationToken)
    {
        var posts = await tagService.GetPostsByTagSlugAsync(slug, cancellationToken);
        return Ok(posts);
    }
}
