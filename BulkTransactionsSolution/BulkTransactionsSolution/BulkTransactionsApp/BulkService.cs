using System.Data;
using System.Globalization;

public sealed class BulkService
{
    private readonly string _connectionString;
    private const int BatchSize = 5000;
    private const int TimeoutSeconds = 600;

    public BulkService(string connectionString) => _connectionString = connectionString;

    public Task BulkInsertTransactionsAsync(string csvPath) =>
        BulkCopyFromCsvAsync(
            csvPath,
            destinationTable: "dbo.Transactions",
            createTable: CreateTransactionsTable,
            addRow: AddTransactionRow);

    public Task BulkLoadUpdatesAsync(string csvPath) =>
        BulkCopyFromCsvAsync(
            csvPath,
            destinationTable: "dbo.Transactions_Staging",
            createTable: CreateStagingTable,
            addRow: AddStagingRow);

    public async Task ApplyUpdatesAsync()
    {
        const string sql = @"
                            UPDATE t
                            SET
                                t.TransactionDate = s.TransactionDate,
                                t.Amount = s.Amount
                            FROM dbo.Transactions t
                            JOIN dbo.Transactions_Staging s
                              ON s.TransactionId = t.TransactionId;

                            TRUNCATE TABLE dbo.Transactions_Staging;
                            ";

        await using var conn = new Microsoft.Data.SqlClient.SqlConnection(_connectionString);
        await conn.OpenAsync();

        await using var cmd = new Microsoft.Data.SqlClient.SqlCommand(sql, conn)
        {
            CommandTimeout = TimeoutSeconds
        };

        await cmd.ExecuteNonQueryAsync();
    }

    private async Task BulkCopyFromCsvAsync(
        string csvPath,
        string destinationTable,
        Func<DataTable> createTable,
        Action<DataTable, string[]> addRow)
    {
        if (!File.Exists(csvPath))
            throw new FileNotFoundException("CSV file not found.", csvPath);

        await using var conn = new Microsoft.Data.SqlClient.SqlConnection(_connectionString);
        await conn.OpenAsync();

        var table = createTable();

        using var bulk = new Microsoft.Data.SqlClient.SqlBulkCopy(
            conn,
            Microsoft.Data.SqlClient.SqlBulkCopyOptions.TableLock,
            null)
        {
            DestinationTableName = destinationTable,
            BatchSize = BatchSize,
            BulkCopyTimeout = TimeoutSeconds
        };

        // map DataTable columns -> SQL columns (same names)
        foreach (DataColumn col in table.Columns)
            bulk.ColumnMappings.Add(col.ColumnName, col.ColumnName);

        using var reader = new StreamReader(csvPath);

        string? line;
        var isFirstLine = true;

        while ((line = await reader.ReadLineAsync()) != null)
        {
            line = line.Trim();
            if (line.Length == 0) continue;

            // Header skip (simple and reliable)
            if (isFirstLine && line.StartsWith("TransactionId", StringComparison.OrdinalIgnoreCase))
            {
                isFirstLine = false;
                continue;
            }
            isFirstLine = false;

            var parts = line.Split(',');
            addRow(table, parts);

            if (table.Rows.Count >= BatchSize)
            {
                await bulk.WriteToServerAsync(table);
                table.Clear();
            }
        }

        if (table.Rows.Count > 0)
            await bulk.WriteToServerAsync(table);
    }

    private static DataTable CreateTransactionsTable()
    {
        var t = new DataTable();
        t.Columns.Add("TransactionId", typeof(int));
        t.Columns.Add("AccountId", typeof(int));
        t.Columns.Add("TransactionDate", typeof(DateTime));
        t.Columns.Add("Amount", typeof(decimal));
        return t;
    }

    private static DataTable CreateStagingTable()
    {
        var t = new DataTable();
        t.Columns.Add("TransactionId", typeof(int));
        t.Columns.Add("TransactionDate", typeof(DateTime));
        t.Columns.Add("Amount", typeof(decimal));
        return t;
    }

    private static void AddTransactionRow(DataTable table, string[] v)
    {
        table.Rows.Add(
            int.Parse(v[0].Trim(), CultureInfo.InvariantCulture),
            int.Parse(v[1].Trim(), CultureInfo.InvariantCulture),
            DateTime.Parse(v[2].Trim(), CultureInfo.InvariantCulture),
            decimal.Parse(v[3].Trim(), CultureInfo.InvariantCulture)
        );
    }

    private static void AddStagingRow(DataTable table, string[] v)
    {
        table.Rows.Add(
            int.Parse(v[0].Trim(), CultureInfo.InvariantCulture),
            DateTime.Parse(v[1].Trim(), CultureInfo.InvariantCulture),
            decimal.Parse(v[2].Trim(), CultureInfo.InvariantCulture)
        );
    }
}