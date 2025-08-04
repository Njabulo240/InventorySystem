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

            Console.WriteLine($"Inserted: {inserter.inserted.Count()}");
            Console.WriteLine($"Not inserted: {inserter.notInserted.Count()}");

            if (output.Length > 0)
            {
                var sb = new StringBuilder();
                foreach (var entry in inserter.inserted)
                {
                    sb.AppendLine($"{entry.EmployeeNumber}: OK");
                }
                foreach (var entry in inserter.notInserted)
                {
                    sb.AppendLine($"{entry.Item1.EmployeeNumber}: {entry.Item2}");
                }
                await File.WriteAllTextAsync(output, sb.ToString());
            }
        }
        return 0;
    }
}

