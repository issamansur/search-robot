namespace SearchRobot.Core.ContentParser.WebApi.Options;

public class ParserOptions
{
    public const string SectionName = "Parser";

    public string[] ExcludedDomains { get; init; } = [];
    public string[] AllowedSchemes { get; init; } = ["http", "https"];
    public string FrontierUrl { get; init; } = "http://localhost:5016";
}
