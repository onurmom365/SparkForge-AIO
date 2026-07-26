using System.Collections.Generic;

namespace SparkForge.Core.Contracts;

public sealed record PortraitResolution(CharacterRecord Character, PortraitCandidate? Selected, IReadOnlyList<PortraitCandidate> Candidates, string Explanation, bool UsedFallback);
