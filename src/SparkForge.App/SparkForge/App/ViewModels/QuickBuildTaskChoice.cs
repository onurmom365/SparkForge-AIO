using System.Collections.Generic;
using SparkForge.Core.Contracts;

namespace SparkForge.App.ViewModels;

public sealed record QuickBuildTaskChoice(QuickBuildTask Task, string Name, string Description, string Category);

public sealed record QuickBuildTaskGroup(string Name, IReadOnlyList<QuickBuildTaskChoice> Choices);
