using System.Collections.Generic;

namespace SparkForge.Core.Contracts;

public sealed record DuplicateRecord(string Confidence, string Reason, IReadOnlyList<JsonReference> References, bool IsExactSameFileDuplicate);
