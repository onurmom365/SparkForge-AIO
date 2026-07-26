namespace SparkForge.Core.Contracts;

public sealed record SlotCoordinate(int Panel, int Slot, bool IsUnsupported = false);
