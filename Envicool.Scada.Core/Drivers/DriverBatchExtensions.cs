namespace Envicool.Scada.Core.Drivers;

public static class DriverBatchExtensions
{
    public static async Task<IReadOnlyList<WriteResult>> WriteManyAsync(
        this IDriver driver,
        IReadOnlyList<WriteRequest> requests,
        CancellationToken cancellationToken = default)
    {
        if (requests.Count == 0)
            return [];

        var results = new List<WriteResult>(requests.Count);
        foreach (var request in requests)
        {
            cancellationToken.ThrowIfCancellationRequested();
            results.Add(await driver.WriteAsync(request, cancellationToken));
        }

        return results;
    }
}
