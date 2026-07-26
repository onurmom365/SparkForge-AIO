using System;
using System.Collections.Generic;

namespace SparkForge.Core.Contracts;

public sealed record JsonReferenceIndexSnapshot(IReadOnlyList<IndexedJsonEntry> Entries, IReadOnlyList<JsonReference> References, IReadOnlyList<TransformationReference> Transformations, IReadOnlyList<string> Warnings, int FilesDiscovered, int FilesParsed, DateTimeOffset IndexedAtUtc, bool IsPartial);
