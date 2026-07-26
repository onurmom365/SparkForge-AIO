namespace SparkForge.Core.Settings;

public sealed record SettingsLocation(string RootDirectory, string SettingsFile, string CacheDirectory, string WorkspaceDirectory, string LogDirectory, bool PortableMode);
