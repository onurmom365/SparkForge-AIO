using SparkForge.Core.Settings;

namespace SparkForge.Core.Contracts;

public sealed record QuickBuildExportRequest(QuickBuildExportKind Kind, string Destination, string PackageName, string JsonFileName, SparkForgeSettings Settings, bool RegisterDirectJson = false, bool ConfirmLiveWrite = false, string RegistrationSection = "Default", bool ConfirmOverwriteExisting = false);
