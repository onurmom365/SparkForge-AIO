using System.Collections.Generic;

namespace SparkForge.App.ViewModels;

public sealed record ResourceCategory(string Name, IReadOnlyList<ResourceArticle> Articles);
