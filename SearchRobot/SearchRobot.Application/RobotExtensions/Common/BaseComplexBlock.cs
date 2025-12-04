using System.Runtime.CompilerServices;
using SearchRobot.Domain.Entities;

namespace SearchRobot.Application.RobotExtensions.Common;

public abstract class BaseComplexBlock : IBlock
{
    private BaseComplexBlock? NextBlock { get; set; }

    public void AddNext(BaseComplexBlock block)
    {
        NextBlock = block;
    }

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        await ProcessCurrentAsync(cancellationToken);

        if (NextBlock is not null)
        {
            await NextBlock.StartAsync(cancellationToken);
        }
    }

    protected abstract Task ProcessCurrentAsync(CancellationToken cancellationToken);
}