using TinyCsvParser;
using Microsoft.Extensions.Configuration;
using System.Data;
using System.Text;
using InventrySystem.Batch.DAL;
using InventrySystem.Batch.Model;

namespace InventrySystem.Batch;

public class ImportDevices
{
    public async static Task<int> Main(string[] args)
    {
        if (args.Length < 1 || args.Length > 2)
        {
            Console.WriteLine("USAGE: ImportDevices <Path to import CSV file> [<Path to report file>]");
            return -1;
        }

        var inputCSV = args[0];
        if (!File.Exists(inputCSV))
        {
            Console.WriteLine($"File {inputCSV} does not exist.");
            return -2;
        }

        var output = (args.Length >= 2) ? args[1] : "";

        var configuration = new ConfigurationBuilder()
                .AddJsonFile("appsettings.json", optional: false)
                .Build();
        var sqlConnection = configuration.GetConnectionString("sqlConnection");

        var csvParserOptions = new CsvParserOptions(true, ';');
        var csvMapper = new CsvDeviceMapping();
        var csvParser = new CsvParser<DeviceInfo>(csvParserOptions, csvMapper);

        var result = csvParser
            .ReadFromFile(inputCSV, Encoding.UTF8)
            .ToList();

        if (result.Count > 0)
        {
            var brandCache = new BrandCache(sqlConnection);
            var categoryCache = new CategoryCache(sqlConnection);
            var supplierCache = new SupplierCache(sqlConnection);

            var inserter = new DeviceInserter(sqlConnection);

            foreach (var device in result.Select(r => r.Result))
            {
                device.CategoryId = await categoryCache.Get(device.Category);
                device.BrandId = await brandCache.Get(device.Brand);
                device.SupplierId = await supplierCache.Get(device.Supplier);
                inserter.Add(device);
            }

            await inserter.Flush();

            Console.WriteLine($"Inserted    : {inserter.Entries.Where(e => e.Item2 == DbStatus.Inserted).Count()}");
            Console.WriteLine($"Not inserted: {inserter.Entries.Where(e => e.Item2 != DbStatus.Inserted).Count()}");

            if (output.Length > 0)
            {
                using (var writer = new StreamWriter(output))
                {
                    foreach (var entry in inserter.Entries)
                    {
                        await writer.WriteLineAsync($"{entry.Item1.Name}: {entry.Item2}");
                    }
                }
            }
        }

        return 0;
    }
}
