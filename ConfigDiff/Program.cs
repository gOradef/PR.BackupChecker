using CreateConfig;
using Shared.Models.Config;
using System.Text.Json;

namespace ConfigDiff
{
    internal class Program
    {
        private static IEnumerable<HostConfig> CurrentConfig;
        private static Dictionary<string, List<ResultItem>> NewPaths = new();
        private static Dictionary<string, Dictionary<string, string>> Results = new(); // Изменено на Dictionary

        private static void LoadCurrentConfig()
        {
            if (!File.Exists("hosts.json"))
                throw new FileNotFoundException("Config file not found");

            try
            {
                CurrentConfig = Shared.HostLoader.LoadCurrentConfig();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error loading config: {ex.Message}");
                throw;
            }
        }

        // 1. Using creditional data from current config load scan them for new paths;
        private static void ResolveNewPaths()
        {
            List<Task> tasks = new();
            foreach (var hostConfig in CurrentConfig)
            {
                tasks.Add(Task.Run(() =>
                {
                    try
                    {
                        // Ftp
                        var creds = hostConfig.Creditionals.Ftp;
                        using var client = new FluentFTP.FtpClient(hostConfig.Creditionals.Host, creds.User, creds.Password);
                        client.Config.EncryptionMode = FluentFTP.FtpEncryptionMode.Explicit;
                        client.Config.ValidateAnyCertificate = true;

                        client.Connect();

                        // Resolve paths
                        var resolver = new HostPathsResolver(client);
                        resolver.SetWorkingDirectory(hostConfig.Creditionals.Ftp.PathToRootBackupFolder);

                        var resultPaths = resolver.GetPaths();

                        lock (NewPaths)
                        {
                            NewPaths[hostConfig.Creditionals.Host] = resultPaths;
                        }
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"=== EXCEPTION for {hostConfig.Creditionals.Host} ===");
                        Console.WriteLine(ex.Message);
                    }
                }));
            }

            Task.WaitAll(tasks);
        }

        private enum PathDiffStatus
        {
            REMOVED,   // Path exists in old config but not on FTP
            EXISTS,    // Path exists in both old config and FTP
            NEW_PATH   // Path exists on FTP but not in old config
        }

        // 2. Compare and send data about any changes in paths between current and new config;
        private static void ComparePaths()
        {
            foreach (var hostConfig in CurrentConfig)
            {
                var result = new Dictionary<string, string>();

                var oldPaths = hostConfig.Paths?.Select(p => p.Path).ToHashSet() ?? new HashSet<string>();

                NewPaths.TryGetValue(hostConfig.Creditionals.Host, out var newPathsList);
                var newPaths = newPathsList?.Select(p => p.HostPath.Path).ToHashSet() ?? new HashSet<string>();

                // Check old paths
                foreach (var oldPath in oldPaths)
                {
                    if (newPaths.Contains(oldPath))
                    {
                        result[oldPath] = nameof(PathDiffStatus.EXISTS);
                    }
                    else
                    {
                        result[oldPath] = nameof(PathDiffStatus.REMOVED);
                    }
                }

                // Check new paths (that don't exist in old config)
                foreach (var newPath in newPaths)
                {
                    if (!oldPaths.Contains(newPath))
                    {
                        result[newPath] = nameof(PathDiffStatus.NEW_PATH);
                    }
                }

                Results[hostConfig.Creditionals.Host] = result;
            }
        }

        private static void OutputResults()
        {
            Console.WriteLine("=== Configuration Comparison Results ===");
            Console.WriteLine();

            // Цветной вывод в консоль
            foreach (var hostResult in Results)
            {
                Console.WriteLine($"Host: {hostResult.Key}");
                Console.WriteLine(new string('-', 50));

                var paths = hostResult.Value;
                var newCount = paths.Count(p => p.Value == nameof(PathDiffStatus.NEW_PATH));
                var removedCount = paths.Count(p => p.Value == nameof(PathDiffStatus.REMOVED));
                var existsCount = paths.Count(p => p.Value == nameof(PathDiffStatus.EXISTS));

                Console.WriteLine($"Total: {paths.Count} | New: {newCount} | Removed: {removedCount} | Unchanged: {existsCount}");
                Console.WriteLine();

                foreach (var item in paths.OrderBy(p => p.Value))
                {
                    var status = item.Value;
                    var path = item.Key;

                    Console.ForegroundColor = status switch
                    {
                        nameof(PathDiffStatus.NEW_PATH) => ConsoleColor.Green,
                        nameof(PathDiffStatus.REMOVED) => ConsoleColor.Red,
                        nameof(PathDiffStatus.EXISTS) => ConsoleColor.Gray,
                        _ => ConsoleColor.Gray
                    };

                    // Добавляем символ для наглядности
                    var symbol = status switch
                    {
                        nameof(PathDiffStatus.NEW_PATH) => "➕",
                        nameof(PathDiffStatus.REMOVED) => "➖",
                        nameof(PathDiffStatus.EXISTS) => "✔️",
                        _ => " "
                    };

                    Console.WriteLine($"{symbol} [{status}] {path}");
                    Console.ResetColor();
                }
                Console.WriteLine();
                Console.WriteLine(new string('=', 60));
                Console.WriteLine();
            }

            // Формируем JSON сводку
            var jsonSummary = new
            {
                summary = new
                {
                    total_hosts = Results.Count,
                    hosts = Results.Select(r => new
                    {
                        host = r.Key,
                        total_paths = r.Value.Count,
                        new_paths = r.Value.Count(v => v.Value == nameof(PathDiffStatus.NEW_PATH)),
                        removed_paths = r.Value.Count(v => v.Value == nameof(PathDiffStatus.REMOVED)),
                        unchanged_paths = r.Value.Count(v => v.Value == nameof(PathDiffStatus.EXISTS))
                    }).ToList()
                },
                details = Results.ToDictionary(
                    kvp => kvp.Key,
                    kvp => kvp.Value
                )
            };

            var jsonOptions = new JsonSerializerOptions
            {
                WriteIndented = true,
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase
            };

            var jsonOutput = JsonSerializer.Serialize(jsonSummary, jsonOptions);

            Console.WriteLine("=== JSON Summary ===");
            Console.WriteLine(jsonOutput);

            var simplified = Results.ToDictionary(
                kvp => kvp.Key,
                kvp => kvp.Value
            );

            var simplifiedJson = JsonSerializer.Serialize(simplified, jsonOptions);

            Console.WriteLine("\n=== Simplified JSON (saved to comparison_simplified.json) ===");
            Console.WriteLine(simplifiedJson);
        }

        static void Main(string[] args)
        {
            try
            {
                Console.WriteLine("Loading current config...");
                LoadCurrentConfig();

                Console.WriteLine("Scanning FTP servers for new paths...");
                ResolveNewPaths();

                Console.WriteLine("Comparing paths...");
                ComparePaths();

                Console.WriteLine("Outputting results...");
                OutputResults();

                Console.WriteLine("\n✅ Done!");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Fatal error: {ex.Message}");
                Console.WriteLine(ex.StackTrace);
            }
        }
    }
}
