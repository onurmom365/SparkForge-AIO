using System.Collections.Generic;

namespace SparkForge.Core.Contracts;

public sealed record SlotRecommendationResult(SlotCoordinate Requested, SlotCoordinate? Recommended, IReadOnlyList<SlotCoordinate> Alternatives, IReadOnlyList<SlotOccupancy> Matrix, bool RequestedIsOccupied, bool RequestedIsUnsupported, bool IsIndexPartial, string Message);
