using Salon.Domain.Common;
using Salon.Domain.Entities;
using Salon.Domain.Interfaces;

namespace Salon.Application.UseCases.Looks;

public class LookPostDto
{
    public int Id { get; set; }
    public string AuthorName { get; set; } = string.Empty;
    public string Caption { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public DateTime? ReviewedAt { get; set; }
}

public class SubmitLookPostCommand
{
    public string AuthorName { get; set; } = string.Empty;
    public string Caption { get; set; } = string.Empty;
    public string StoredFileName { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
}

public class SubmitLookPostHandler
{
    private readonly ILookPostRepository _posts;

    public SubmitLookPostHandler(ILookPostRepository posts) => _posts = posts;

    public async Task<LookPostDto> Handle(SubmitLookPostCommand command)
    {
        var post = new LookPost(command.AuthorName, command.Caption, command.StoredFileName, command.ContentType);
        await _posts.AddAsync(post);
        return ToDto(post);
    }

    internal static LookPostDto ToDto(LookPost post) => new()
    {
        Id = post.Id,
        AuthorName = post.AuthorName,
        Caption = post.Caption,
        Status = post.Status,
        CreatedAt = post.CreatedAt,
        ReviewedAt = post.ReviewedAt
    };
}

public class GetLookPostsHandler
{
    private readonly ILookPostRepository _posts;

    public GetLookPostsHandler(ILookPostRepository posts) => _posts = posts;

    public async Task<List<LookPostDto>> Handle(string? status)
    {
        if (status is not null
            && status is not (LookPost.PendingStatus or LookPost.ApprovedStatus or LookPost.RejectedStatus))
            throw new DomainException("Unknown status.", "Ese estado no existe.");

        var posts = await _posts.ListAsync(status);
        return posts.Select(SubmitLookPostHandler.ToDto).ToList();
    }
}

public class GetPublicLooksHandler
{
    private readonly ILookPostRepository _posts;

    public GetPublicLooksHandler(ILookPostRepository posts) => _posts = posts;

    public async Task<List<LookPostDto>> Handle()
    {
        var posts = await _posts.ListAsync(LookPost.ApprovedStatus);
        return posts.Select(SubmitLookPostHandler.ToDto).ToList();
    }
}

public class ReviewLookPostHandler
{
    private readonly ILookPostRepository _posts;

    public ReviewLookPostHandler(ILookPostRepository posts) => _posts = posts;

    public async Task<LookPostDto> Approve(int id) => await Review(id, post => post.Approve());

    public async Task<LookPostDto> Reject(int id) => await Review(id, post => post.Reject());

    private async Task<LookPostDto> Review(int id, Action<LookPost> change)
    {
        var post = await _posts.GetByIdAsync(id)
            ?? throw new NotFoundException("LookPost", id);
        change(post);
        await _posts.SaveAsync();
        return SubmitLookPostHandler.ToDto(post);
    }
}

public class GetLookPostFileHandler
{
    private readonly ILookPostRepository _posts;

    public GetLookPostFileHandler(ILookPostRepository posts) => _posts = posts;

    public async Task<LookPost> Handle(int id, bool approvedOnly)
    {
        var post = await _posts.GetByIdAsync(id)
            ?? throw new NotFoundException("LookPost", id);
        if (approvedOnly && post.Status != LookPost.ApprovedStatus)
            throw new NotFoundException("LookPost", id);
        return post;
    }
}
