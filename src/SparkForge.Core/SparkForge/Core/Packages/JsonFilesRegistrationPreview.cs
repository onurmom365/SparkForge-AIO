using System.Collections.Generic;

namespace SparkForge.Core.Packages;

public sealed record JsonFilesRegistrationPreview(string JsonFilesPath, string Section, string RegistrationName, string SourceSha256, bool IsValid, bool AlreadyRegistered, string BeforeJson, string AfterJson, IReadOnlyList<string> Warnings, IReadOnlyList<string> Errors);
