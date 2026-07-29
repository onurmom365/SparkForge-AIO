using System;
using System.IO;
using System.Linq;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;
using SparkForge.Core.Contracts;
using SparkForge.Core.Json;
using SparkForge.Core.Persistence;

namespace SparkForge.Infrastructure.Diagnostics;

public sealed class ConflictRepairService(
    IJsonDocumentService documents,
    IAtomicJsonFileWriter writer,
    ISlotRecommendationService slots) : IConflictRepairService
{
    public ConflictRepairPreview Preview(
        JsonReferenceIndexSnapshot index,
        ConflictRecord conflict,
        string selectedPath)
    {
        ArgumentNullException.ThrowIfNull(index);
        ArgumentNullException.ThrowIfNull(conflict);
        ArgumentException.ThrowIfNullOrWhiteSpace(selectedPath);
        string fullPath = Path.GetFullPath(selectedPath);
        TransformationReference[] fileRoutes = (conflict.Routes ?? Array.Empty<TransformationReference>())
            .Where(item => item.Path.Equals(fullPath, StringComparison.OrdinalIgnoreCase))
            .ToArray();
        if (fileRoutes.Length == 0)
        {
            throw new InvalidOperationException("The selected file is not part of this conflict.");
        }

        TransformationReference route = fileRoutes
            .OrderByDescending(item => item.EntryName, StringComparer.Ordinal)
            .First();
        if (!route.Panel.HasValue || !route.Slot.HasValue || route.Slot is < 0 or > 3)
        {
            throw new InvalidOperationException("The selected route has no normal Panel/Slot coordinate to repair.");
        }

        JsonReferenceIndexSnapshot filtered = index with
        {
            Transformations = index.Transformations
                .Where(item => !SameEntry(item, route))
                .ToArray()
        };
        SlotRecommendationResult recommendation = slots.Recommend(
            filtered,
            new SlotRecommendationRequest(
                route.TargetCharacterId,
                route.SupportCharacterId,
                route.ResultingCharacterId,
                route.Panel.Value,
                route.Slot.Value));
        SlotCoordinate destination = recommendation.Recommended
            ?? throw new InvalidOperationException("No free supported Panel/Slot coordinate is available for this source and partner context.");
        if (destination.Panel == route.Panel && destination.Slot == route.Slot)
        {
            throw new InvalidOperationException("The selected route no longer requires a coordinate change. Refresh Diagnostics.");
        }

        SparkForgeJsonDocument document = documents.Load(File.ReadAllBytes(fullPath));
        JsonObject updated = (JsonObject)document.Root.DeepClone();
        JsonObject entry = updated[route.GroupName]?[route.EntryName] as JsonObject
            ?? throw new InvalidDataException($"The indexed route {route.GroupName}/{route.EntryName} no longer exists in the selected file.");
        entry["Panel"] = destination.Panel;
        entry["SlotNumber"] = destination.Slot;

        string partner = string.IsNullOrWhiteSpace(route.SupportCharacterId)
            ? "none"
            : route.SupportCharacterId;
        string summary =
            $"{Path.GetFileName(fullPath)} - {route.GroupName}/{route.EntryName}\n" +
            $"Source {route.TargetCharacterId} - partner {partner} - result {route.ResultingCharacterId}\n" +
            $"Panel {route.Panel} / Slot {route.Slot} -> Panel {destination.Panel} / Slot {destination.Slot}\n" +
            "Only this one entry in this one file will change. The preview has not written to disk.";
        return new ConflictRepairPreview(
            fullPath,
            route.SourceBucket,
            route.GroupName,
            route.EntryName,
            route.TargetCharacterId,
            route.SupportCharacterId,
            route.ResultingCharacterId,
            route.Panel.Value,
            route.Slot.Value,
            destination.Panel,
            destination.Slot,
            updated,
            summary);
    }

    public Task<AtomicJsonWriteResult> ApplyAsync(
        ConflictRepairPreview preview,
        bool approved,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(preview);
        if (!approved)
        {
            throw new InvalidOperationException("Approve the reviewed one-file repair before writing.");
        }
        return writer.WriteAsync(
            new AtomicJsonWriteRequest(
                preview.SourcePath,
                preview.UpdatedDocument,
                CreateBackup: true,
                OverwriteExisting: true),
            cancellationToken);
    }

    public Task<AtomicJsonWriteResult> RestoreAsync(
        string backupPath,
        string destinationPath,
        bool approved,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(backupPath);
        ArgumentException.ThrowIfNullOrWhiteSpace(destinationPath);
        if (!approved)
        {
            throw new InvalidOperationException("Approve the reviewed restore before writing.");
        }
        string source = Path.GetFullPath(backupPath);
        if (!File.Exists(source))
        {
            throw new FileNotFoundException("The selected safety backup no longer exists.", source);
        }
        SparkForgeJsonDocument backup = documents.Load(File.ReadAllBytes(source));
        return writer.WriteAsync(
            new AtomicJsonWriteRequest(
                Path.GetFullPath(destinationPath),
                backup.Root,
                CreateBackup: true,
                OverwriteExisting: true),
            cancellationToken);
    }

    private static bool SameEntry(TransformationReference left, TransformationReference right)
    {
        return left.Path.Equals(right.Path, StringComparison.OrdinalIgnoreCase)
            && left.GroupName.Equals(right.GroupName, StringComparison.Ordinal)
            && left.EntryName.Equals(right.EntryName, StringComparison.Ordinal);
    }
}
