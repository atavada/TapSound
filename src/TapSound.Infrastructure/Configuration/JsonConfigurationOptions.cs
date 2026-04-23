namespace TapSound.Infrastructure.Configuration;

public sealed class JsonConfigurationOptions
{
    public JsonConfigurationOptions(string configFilePath)
    {
        ConfigFilePath = configFilePath;
    }

    public string ConfigFilePath { get; }
}
