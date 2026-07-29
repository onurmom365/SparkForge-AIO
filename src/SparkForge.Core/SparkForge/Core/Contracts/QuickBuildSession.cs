using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using SparkForge.Core.Json;

namespace SparkForge.Core.Contracts;

public sealed class QuickBuildSession
{
    private readonly Dictionary<string, string> values = new Dictionary<string, string>(StringComparer.Ordinal);

    private readonly List<QuickBuildSection> completedSections = new List<QuickBuildSection>();

    private BuilderPreview? currentPreview;

    private static readonly JsonSerializerOptions PreviewOptions = new JsonSerializerOptions
    {
        WriteIndented = true
    };

    public QuickBuildTask Task { get; private set; }

    public CharacterRecord? PrimaryCharacter { get; private set; }

    public CharacterRecord? SecondaryCharacter { get; private set; }

    public CharacterRecord? ResultCharacter { get; private set; }

    public IReadOnlyDictionary<string, string> Values => values;

    public BuilderPreview? GeneratedPreview => ComposePreview();

    public BuilderPreview? CurrentPreview => currentPreview;

    public IReadOnlyList<QuickBuildSection> CompletedSections => completedSections;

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
            currentPreview = null;
            IsDirty = true;
        }
    }

    public void SelectCharacters(CharacterRecord? primary, CharacterRecord? secondary, CharacterRecord? result)
    {
        PrimaryCharacter = primary;
        SecondaryCharacter = secondary;
        ResultCharacter = result;
        currentPreview = null;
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
        currentPreview = null;
        IsDirty = true;
    }

    public string? GetValue(string key)
    {
        return values.GetValueOrDefault(key);
    }

    public void SetGeneratedPreview(BuilderPreview preview)
    {
        currentPreview = preview ?? throw new ArgumentNullException("preview");
        IsDirty = true;
    }

    public void CommitGeneratedPreview(string label, QuickBuildTask task, string? targetCharacterId)
    {
        if (currentPreview == null)
        {
            throw new InvalidOperationException("Generate a valid section preview before adding it to the build.");
        }
        if (!currentPreview.IsValid)
        {
            throw new InvalidOperationException("An invalid section cannot be added to the build.");
        }

        completedSections.Add(new QuickBuildSection(
            string.IsNullOrWhiteSpace(label) ? task.ToString() : label.Trim(),
            task,
            string.IsNullOrWhiteSpace(targetCharacterId) ? null : targetCharacterId.Trim(),
            currentPreview));
        currentPreview = null;
        IsDirty = true;
    }

    public bool RemoveLastCompletedSection()
    {
        if (completedSections.Count == 0)
        {
            return false;
        }

        completedSections.RemoveAt(completedSections.Count - 1);
        currentPreview = null;
        IsDirty = true;
        return true;
    }

    public void ClearCompletedSections()
    {
        completedSections.Clear();
        currentPreview = null;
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

    public void DetachSource()
    {
        SourceDocument = null;
        SourcePath = null;
        OriginalSourceJson = null;
        IsDirty = false;
    }

    private BuilderPreview? ComposePreview()
    {
        BuilderPreview[] previews = completedSections.Select(section => section.Preview)
            .Concat(currentPreview == null ? Array.Empty<BuilderPreview>() : new[] { currentPreview })
            .ToArray();
        if (previews.Length == 0)
        {
            return null;
        }

        List<BuiltActionEntry> entries = new List<BuiltActionEntry>();
        List<string> warnings = new List<string>();
        List<string> errors = new List<string>();
        JsonObject document = new JsonObject { ["ZeroSparkVersion"] = 1 };
        HashSet<string> usedAddresses = new HashSet<string>(StringComparer.Ordinal);

        foreach (BuilderPreview preview in previews)
        {
            warnings.AddRange(preview.Warnings);
            errors.AddRange(preview.Errors);
            foreach (BuiltActionEntry source in preview.Entries)
            {
                string entryName = UniqueEntryName(source.GroupName, source.EntryName, usedAddresses);
                BuiltActionEntry entry = source with
                {
                    EntryName = entryName,
                    Value = (JsonObject)source.Value.DeepClone()
                };
                entries.Add(entry);

                if (document[entry.GroupName] is not JsonObject group)
                {
                    group = new JsonObject();
                    document[entry.GroupName] = group;
                }
                group[entry.EntryName] = entry.Value.DeepClone();
            }
        }

        return new BuilderPreview(
            entries,
            document,
            document.ToJsonString(PreviewOptions),
            warnings.Distinct(StringComparer.Ordinal).ToArray(),
            errors.Distinct(StringComparer.Ordinal).ToArray());
    }

    private static string UniqueEntryName(string groupName, string requestedName, ISet<string> usedAddresses)
    {
        string candidate = requestedName;
        int suffix = 2;
        while (!usedAddresses.Add(groupName + "\u001f" + candidate))
        {
            candidate = requestedName + "_" + suffix++;
        }
        return candidate;
    }
}
