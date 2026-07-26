using SparkForge.Core.Packages;

namespace SparkForge.App.ViewModels;

public sealed record TemplateChoice(string Name, bool IsUserTemplate, BuiltInTemplateId? BuiltInId);
