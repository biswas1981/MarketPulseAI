namespace MarketPulse.Core.Commands;

public static class CommandStatuses
{
    public const string Submitted = "Submitted";
    public const string PlanReady = "PlanReady";
    public const string AwaitingApproval = "AwaitingApproval";
    public const string Running = "Running";
    public const string Completed = "Completed";
    public const string CompletedWithWarnings = "CompletedWithWarnings";
    public const string Failed = "Failed";
    public const string Cancelled = "Cancelled";
}

public static class CommandStepStatuses
{
    public const string Pending = "Pending";
    public const string Running = "Running";
    public const string Succeeded = "Succeeded";
    public const string Blocked = "Blocked";
    public const string Skipped = "Skipped";
    public const string Failed = "Failed";
    public const string Cancelled = "Cancelled";
}