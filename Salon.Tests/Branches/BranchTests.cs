using FluentAssertions;
using Salon.Domain.Common;
using Salon.Domain.Entities;

namespace Salon.Tests.Branches;

public class BranchTests
{
    [Fact]
    public void Create_WithoutName_Throws()
    {
        var act = () => new Branch("  ", null, null);
        act.Should().Throw<DomainException>();
    }

    [Fact]
    public void AssignBranch_RejectsMissingBranch()
    {
        var booking = new Booking(
            1, 1, 1,
            DateTime.UtcNow.Date.AddDays(1),
            new TimeSpan(10, 0, 0),
            new TimeSpan(11, 0, 0),
            100m);

        var act = () => booking.AssignBranch(0);
        act.Should().Throw<DomainException>();
        booking.AssignBranch(2);
        booking.BranchId.Should().Be(2);
    }
}
