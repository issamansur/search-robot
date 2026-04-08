namespace SearchRobot.Infrastructure.Persistence.Services;

public class DomainInfo
{
    public string Domain { get; set; } = string.Empty;
    public List<string> Subdomains { get; set; } = [];
    public int Count { get; set; }
    public List<DomainInfo> External { get; set; } = [];
}
