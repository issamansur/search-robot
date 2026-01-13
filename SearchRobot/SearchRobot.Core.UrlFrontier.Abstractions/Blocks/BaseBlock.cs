namespace SearchRobot.Core.UrlFrontier.Abstractions.Blocks;

public abstract class BaseBlock
{
    public BaseBlock? NextBlock { get; private set; }

    public void AddNext(BaseBlock block)
    {
        if (NextBlock is not null)
        {
            throw new InvalidOperationException("Cannot add more than one block");
        } 

        NextBlock = block;
    }

    protected abstract Task ProcessCurrentAsync(CancellationToken cancellationToken);

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        await ProcessCurrentAsync(cancellationToken);

        if (NextBlock is not null)
        {
            await NextBlock.StartAsync(cancellationToken);
        }
    }
}