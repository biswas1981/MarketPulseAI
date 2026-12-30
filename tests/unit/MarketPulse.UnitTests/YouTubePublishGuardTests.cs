using MarketPulse.YouTube;

namespace MarketPulse.UnitTests;

public sealed class YouTubePublishGuardTests
{
    [Fact]
    public void Denies_publish_without_explicit_approval()
    {
        var result = YouTubePublishGuard.Evaluate(PublishApprovalState.PendingReview, explicitUserApproval: false);

        Assert.False(result.Allowed);
    }

    [Fact]
    public void Denies_approved_state_without_explicit_user_flag()
    {
        var result = YouTubePublishGuard.Evaluate(PublishApprovalState.Approved, explicitUserApproval: false);

        Assert.False(result.Allowed);
    }

    [Fact]
    public void Allows_publish_only_with_approved_state_and_explicit_user_approval()
    {
        var result = YouTubePublishGuard.Evaluate(PublishApprovalState.Approved, explicitUserApproval: true);

        Assert.True(result.Allowed);
    }
}
