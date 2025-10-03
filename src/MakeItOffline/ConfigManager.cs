using System.Text.Json;

namespace MakeItOffline;

public class ConfigManager
{
    private readonly string _configPath;
    private AppConfig? _config;

    public ConfigManager()
    {
        var appDataPath = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        var configDir = Path.Combine(appDataPath, "MakeItOffline");
        
        if (!Directory.Exists(configDir))
        {
            Directory.CreateDirectory(configDir);
        }
        
        _configPath = Path.Combine(configDir, "config.json");
    }

    public AppConfig Load()
    {
        if (_config != null)
        {
            return _config;
        }

        if (File.Exists(_configPath))
        {
            try
            {
                var json = File.ReadAllText(_configPath);
                _config = JsonSerializer.Deserialize<AppConfig>(json) ?? new AppConfig();
            }
            catch
            {
                _config = new AppConfig();
            }
        }
        else
        {
            _config = new AppConfig();
        }

        return _config;
    }

    public void Save(AppConfig config)
    {
        _config = config;
        var json = JsonSerializer.Serialize(config, new JsonSerializerOptions 
        { 
            WriteIndented = true 
        });
        File.WriteAllText(_configPath, json);
    }

    public string GetConfigPath() => _configPath;
}
