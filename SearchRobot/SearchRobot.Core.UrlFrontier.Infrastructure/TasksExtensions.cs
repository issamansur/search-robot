namespace SearchRobot.Core.UrlFrontier.Infrastructure;

public static class TasksExtensions
{
    public static Task StartLongRunning(
        Func<CancellationToken, Task> pump,
        CancellationToken token,
        Action<Exception>? onFault = null,
        Action? onCanceled = null)
    {
        var task = Task.Factory
            .StartNew(() => pump(token),
                token,
                TaskCreationOptions.LongRunning,
                TaskScheduler.Default)
            .Unwrap();

        task.ContinueWith(
            t => onFault?.Invoke(t.Exception!.GetBaseException()),
            TaskContinuationOptions.OnlyOnFaulted | TaskContinuationOptions.ExecuteSynchronously);

        task.ContinueWith(
            _ => onCanceled?.Invoke(),
            TaskContinuationOptions.OnlyOnCanceled | TaskContinuationOptions.ExecuteSynchronously);

        return task;
    }
}