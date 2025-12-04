using SearchRobot.Domain.Enums;

namespace SearchRobot.Domain.Entities;

public sealed class UrlObject
{
    public string Url { get; init; }
    public UrlState State { get; private set; }
    
    // For EF
    private UrlObject()
    {
    }

    public UrlObject(string url)
    {
        Url = url;
        State = UrlState.Ready;
    }
}