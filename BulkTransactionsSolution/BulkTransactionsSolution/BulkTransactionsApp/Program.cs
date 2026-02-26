class Program
{
    static async Task Main(string[] args)
    {
        var connectionString = "connection string";

        var insertcsvfilepath = "";
        var updatecsvfilepath = "";

        var service = new BulkService(connectionString);

        await service.BulkInsertTransactionsAsync(insertcsvfilepath);
        await service.BulkLoadUpdatesAsync(updatecsvfilepath);
        await service.ApplyUpdatesAsync();

        Console.WriteLine("insert and update complete.");
    }
}
