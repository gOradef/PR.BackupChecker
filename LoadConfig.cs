public static void LoadCurrentConfig()
{
    if (!File.Exists("hosts.json"))
        throw new FileNotFoundException("Config file not found");

    try
    {
        var file = File.ReadAllText("hosts.json");
        CurrentConfig = JsonSerializer.Deserialize<List<HostConfig>>(file)!;
    }
    catch (Exception ex)
    {
        Console.WriteLine($"Error loading config: {ex.Message}");
        throw;
    }
}