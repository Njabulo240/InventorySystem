using TinyCsvParser;
using Microsoft.Extensions.Configuration;
using System.Data;
using System.Text;
using InventrySystem.Batch.DAL;
using InventrySystem.Batch.Model;

namespace InventrySystem.Batch;

public class ImportEmployees
{
    public async static Task<int> Main(string[] args)
    {
        if (args.Length < 1 || args.Length > 2)
        {
            Console.WriteLine("USAGE: ImportEmployees <Path to import CSV file> [<Path to report file>]");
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
        var csvMapper = new CsvEmployeeMapping();
        var csvParser = new CsvParser<EmployeeInfo>(csvParserOptions, csvMapper);

        var result = csvParser
            .ReadFromFile(inputCSV, Encoding.UTF8)
            .ToList();

        if (result.Count > 0)
        {
            var inserter = new EmployeeInserter(sqlConnection);

            foreach (var employee in result.Select(r => r.Result))
            {
                inserter.Add(employee);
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

