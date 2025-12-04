namespace SearchRobot.Domain.Enums;

public enum UrlState
{
    Undefined = 0,

    Ready = 1,
    InProgress = 2,
    Completed = 3,
    
    CancelledByUser = 4,
    CancelledBySystem = 5,
}