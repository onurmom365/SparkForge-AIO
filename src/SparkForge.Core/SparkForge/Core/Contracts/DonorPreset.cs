using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace SparkForge.Core.Contracts;

public sealed record DonorPreset(string Name, string? Part1CharacterId, string? Part2CharacterId, string Provenance, string Confidence, IReadOnlyList<string> Prerequisites, [property: JsonIgnore] bool Tested, bool Experimental, string? Notes = null, string Type = "transformation", int? AnimationSelection = null, int? OverwriteSlot = null, string? Id = null, bool BuiltIn = false);
