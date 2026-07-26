using SparkForge.Core.Json;

namespace SparkForge.Core.Projects;

public sealed record ProjectDocumentSummary(string FileName, string FullPath, JsonCharacterEncoding Encoding, string ZeroSparkVersion, int GroupCount, int RecognizedActionCount, int UnknownActionCount, bool IsEmptyShell, ProjectSourceMode SourceMode);
