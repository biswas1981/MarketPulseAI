using MarketPulse.Core.Safety;

namespace MarketPulse.YouTube;

public enum PublishApprovalState
{
    Draft = 0,
    PendingReview = 1,
    Approved = 2,
    Rejected = 3
}

public static class YouTubePublishGuard
{
    public static GuardedOperationResult Evaluate(PublishApprovalState approvalState, bool explicitUserApproval)
    {
        if (SafetyPolicy.Snapshot.AllowUnapprovedYouTubePublish)
        {
            return GuardedOperationResult.Deny("Unapproved publishing must remain disabled.");
        }

        if (approvalState != PublishApprovalState.Approved || !explicitUserApproval)
        {
            return GuardedOperationResult.Deny(
                "YouTube publishing requires explicit user approval. Draft or pending videos cannot be uploaded.");
        }

        return GuardedOperationResult.Allow("Explicit user approval recorded.");
    }
}
