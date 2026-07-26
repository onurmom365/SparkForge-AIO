using System;
using System.Collections.Generic;
using System.IO;
using SparkForge.Core.Json;

namespace SparkForge.Core.Contracts;

public sealed class QuickBuildSession
{
    private readonly Dictionary<string, string> values = new Dictionary<string, string>(StringComparer.Ordinal);

    public QuickBuildTask Task { get; private set; }

    public CharacterRecord? PrimaryCharacter { get; private set; }

    public CharacterRecord? SecondaryCharacter { get; private set; }

    public CharacterRecord? ResultCharacter { get; private set; }

    public IReadOnlyDictionary<string, string> Values => values;

    public BuilderPreview? GeneratedPreview { get; private set; }

    public IReadOnlyList<ConflictRecord> LiveConflicts { get; private set; } = Array.Empty<ConflictRecord>();

    public SlotRecommendationResult? SlotRecommendation { get; private set; }

    public SparkForgeJsonDocument? SourceDocument { get; private set; }

    public string? SourcePath { get; private set; }

    public string? OriginalSourceJson { get; private set; }

    public bool IsDirty { get; private set; }

    public bool HasBeenExported { get; private set; }

    public DateTimeOffset? ExportedAtUtc { get; private set; }

    public QuickBuildSession(QuickBuildTask task = QuickBuildTask.Transformation)
    {
        Task = task;
    }

    public void SelectTask(QuickBuildTask task)
    {
        if (Task != task)
        {
            Task = task;
            GeneratedPreview = null;
            IsDirty = true;
        }
    }

    public void SelectCharacters(CharacterRecord? primary, CharacterRecord? secondary, CharacterRecord? result)
    {
        PrimaryCharacter = primary;
        SecondaryCharacter = secondary;
        ResultCharacter = result;
        GeneratedPreview = null;
        IsDirty = true;
    }

    public void SetValue(string key, string? value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key, "key");
        if (string.IsNullOrWhiteSpace(value))
        {
            values.Remove(key);
        }
        else
        {
            values[key] = value.Trim();
        }
        GeneratedPreview = null;
        IsDirty = true;
    }

    public string? GetValue(string key)
    {
        return values.GetValueOrDefault(key);
    }

    public void SetGeneratedPreview(BuilderPreview preview)
    {
        GeneratedPreview = preview ?? throw new ArgumentNullException("preview");
        IsDirty = true;
    }

    public void SetLiveStatus(IReadOnlyList<ConflictRecord> conflicts, SlotRecommendationResult? recommendation)
    {
        LiveConflicts = conflicts ?? throw new ArgumentNullException("conflicts");
        SlotRecommendation = recommendation;
    }

    public void AttachSource(SparkForgeJsonDocument source, string? sourcePath = null, string? originalSourceJson = null)
    {
        SourceDocument = source ?? throw new ArgumentNullException("source");
        SourcePath = (string.IsNullOrWhiteSpace(sourcePath) ? null : Path.GetFullPath(sourcePath));
        OriginalSourceJson = originalSourceJson;
        IsDirty = false;
    }

    public void MarkExported()
    {
        HasBeenExported = true;
        ExportedAtUtc = DateTimeOffset.UtcNow;
        IsDirty = false;
    }
}
