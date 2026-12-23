using Shared.Models.Config;
using System.Text.Json;

namespace Shared
{
    public static class HostLoader
    {
        public static IEnumerable<Models.Config.HostConfig> LoadCurrentConfig()
        {
            if (!File.Exists("hosts.json"))
                throw new FileNotFoundException("Config file not found");

            try
            {
                var file = File.ReadAllText("hosts.json");
                var CurrentConfig = JsonSerializer.Deserialize<List<Models.Config.HostConfig>>(file);
                return CurrentConfig is not null ? CurrentConfig : [];
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error loading config: {ex.Message}");
                throw new Exception($"Error loading config: {ex.Message}");
            }
        }
    }
}
