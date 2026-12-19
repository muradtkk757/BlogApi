using BlogApi.DTOs;
using BlogApi.Services;
using Microsoft.AspNetCore.Mvc;

namespace BlogApi.Controllers;

/// <summary>
/// Manages comments belonging to blog posts.
/// </summary>
[ApiController]
[Produces("application/json")]
public sealed class CommentsController(ICommentService commentService) : ControllerBase
{
    [HttpPost("api/posts/{postId:guid}/comments")]
    [ProducesResponseType(typeof(CommentResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CommentResponse>> Create(
        Guid postId,
        [FromBody] CreateCommentRequest request,
        CancellationToken cancellationToken)
    {
        var comment = await commentService.CreateAsync(postId, request, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, comment);
    }

    [HttpGet("api/posts/{postId:guid}/comments")]
    [ProducesResponseType(typeof(IReadOnlyList<CommentResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IReadOnlyList<CommentResponse>>> GetByPostId(
        Guid postId,
        CancellationToken cancellationToken)
    {
        var comments = await commentService.GetByPostIdAsync(postId, cancellationToken);
        return Ok(comments);
    }

    [HttpPut("api/comments/{id:guid}")]
    [ProducesResponseType(typeof(CommentResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CommentResponse>> Update(
        Guid id,
        [FromBody] UpdateCommentRequest request,
        CancellationToken cancellationToken)
    {
        var comment = await commentService.UpdateAsync(id, request, cancellationToken);
        return Ok(comment);
    }

    [HttpDelete("api/comments/{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        await commentService.DeleteAsync(id, cancellationToken);
        return NoContent();
    }
}
