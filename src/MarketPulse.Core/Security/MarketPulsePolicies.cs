namespace MarketPulse.Core.Security;

public static class MarketPulsePolicies
{
    public const string AdministratorOnly = "AdministratorOnly";
    public const string AnalystOrAdministrator = "AnalystOrAdministrator";
    public const string ViewerOrAbove = "ViewerOrAbove";
}