using FluentAssertions;
using Salon.Domain.Common;
using Salon.Domain.Entities;

namespace Salon.Tests.Looks;

public class LookPostTests
{
    [Fact]
    public void New_post_waits_for_review()
    {
        var post = new LookPost("Lucía", "Color cobrizo", "file.jpg", "image/jpeg");

        post.Status.Should().Be(LookPost.PendingStatus);
        post.ReviewedAt.Should().BeNull();
    }

    [Fact]
    public void Approve_publishes_a_pending_post()
    {
        var post = new LookPost("Lucía", "Color cobrizo", "file.jpg", "image/jpeg");

        post.Approve();

        post.Status.Should().Be(LookPost.ApprovedStatus);
        post.ReviewedAt.Should().NotBeNull();
    }

    [Fact]
    public void Reject_hides_a_pending_post()
    {
        var post = new LookPost("Lucía", "Color cobrizo", "file.jpg", "image/jpeg");

        post.Reject();

        post.Status.Should().Be(LookPost.RejectedStatus);
    }

    [Fact]
    public void Reviewed_post_cannot_be_approved_again()
    {
        var post = new LookPost("Lucía", "Color cobrizo", "file.jpg", "image/jpeg");
        post.Approve();

        var act = () => post.Reject();

        act.Should().Throw<DomainException>();
    }
}
