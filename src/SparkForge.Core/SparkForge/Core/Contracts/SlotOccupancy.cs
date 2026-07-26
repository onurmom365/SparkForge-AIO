using System.Collections.Generic;

namespace SparkForge.Core.Contracts;

public sealed record SlotOccupancy(int Panel, int Slot, SlotOccupancyState State, IReadOnlyList<TransformationReference> Entries, string Explanation);
