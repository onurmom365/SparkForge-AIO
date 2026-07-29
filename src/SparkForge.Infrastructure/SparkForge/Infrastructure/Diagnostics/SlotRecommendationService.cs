using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using SparkForge.Core.Contracts;

namespace SparkForge.Infrastructure.Diagnostics;

public sealed class SlotRecommendationService : ISlotRecommendationService
{
    private const int MinimumPanel = 0;

    private const int MinimumSlot = 0;

    private const int MaximumSupportedSlot = 3;

    public SlotRecommendationResult Recommend(JsonReferenceIndexSnapshot? index, SlotRecommendationRequest request)
    {
        ArgumentNullException.ThrowIfNull(request, "request");
        ArgumentException.ThrowIfNullOrWhiteSpace(request.TargetCharacterId, "request.TargetCharacterId");
        if (request.MaximumPanel < 0)
        {
            throw new ArgumentOutOfRangeException("request", "Panel and slot bounds are invalid.");
        }
        TransformationReference[] array = (from item in index?.Transformations ?? Array.Empty<TransformationReference>()
                                           where item.TargetCharacterId.Equals(request.TargetCharacterId, StringComparison.OrdinalIgnoreCase)
                                           where SameSupportContext(item.SupportCharacterId, request.SupportCharacterId)
                                           where item.Panel.HasValue && item.Slot.HasValue
                                           select item).ToArray();
        TransformationReference[] array2 = array.Where(delegate (TransformationReference item)
        {
            int? panel2 = item.Panel;
            return panel2.HasValue && panel2.GetValueOrDefault() >= 0 && item.Panel <= request.MaximumPanel;
        }).Where(delegate (TransformationReference item)
        {
            int? slot2 = item.Slot;
            return slot2.HasValue && slot2.GetValueOrDefault() >= 0 && item.Slot <= 3;
        }).ToArray();
        int num = array.Length - array2.Length;
        List<SlotOccupancy> list = new List<SlotOccupancy>();
        for (int panel = 0; panel <= request.MaximumPanel; panel++)
        {
            int slot;
            for (slot = 0; slot <= 3; slot++)
            {
                TransformationReference[] array3 = array2.Where((TransformationReference item) => item.Panel == panel && item.Slot == slot).ToArray();
                if (array3.Length == 0)
                {
                    list.Add(new SlotOccupancy(panel, slot, SlotOccupancyState.Free, Array.Empty<TransformationReference>(), "Free supported slot."));
                    continue;
                }
                bool flag = AreMirrors(index, array3);
                list.Add(new SlotOccupancy(panel, slot, (!flag) ? SlotOccupancyState.Used : SlotOccupancyState.Mirror, array3, flag ? "The same semantic entry appears in multiple source buckets and counts as one occupied choice." : $"{array3.Length} independent transformation entr{((array3.Length == 1) ? "y" : "ies")} use this coordinate."));
            }
        }
        SlotOccupancy slotOccupancy = list.SingleOrDefault((SlotOccupancy item) => item.Panel == request.RequestedPanel && item.Slot == request.RequestedSlot);
        bool flag2 = request.RequestedPanel < 0 || request.RequestedPanel > request.MaximumPanel || request.RequestedSlot < 0 || request.RequestedSlot > 3;
        bool flag3;
        if ((object)slotOccupancy != null)
        {
            SlotOccupancyState state = slotOccupancy.State;
            if ((uint)(state - 1) <= 1u)
            {
                flag3 = true;
                goto IL_02b4;
            }
        }
        flag3 = false;
        goto IL_02b4;
    IL_02b4:
        bool flag4 = flag3;
        SlotCoordinate[] source = (from item in list
                                   where item.State == SlotOccupancyState.Free
                                   orderby (item.Panel != request.RequestedPanel) ? 1 : 0,
                                       ClockwiseDistance(request.RequestedSlot, item.Slot),
                                       Math.Abs(item.Panel - request.RequestedPanel),
                                       item.Panel
                                   select new SlotCoordinate(item.Panel, item.Slot)).ToArray();
        SlotCoordinate recommended = ((flag2 || flag4) ? source.FirstOrDefault() : new SlotCoordinate(request.RequestedPanel, request.RequestedSlot));
        string value = ((num == 0) ? string.Empty : $" {num} imported out-of-range observation(s) were preserved but excluded from occupancy.");
        string message;
        if (flag2)
        {
            message = ((object)recommended == null)
                ? $"Panel {request.RequestedPanel} / Slot {request.RequestedSlot} is invalid or unsupported. Every supported slot 0–3 is occupied; preserve the import or choose a correction manually.{value}"
                : $"Panel {request.RequestedPanel} / Slot {request.RequestedSlot} is invalid or unsupported. Recommended supported correction: Panel {recommended.Panel} / Slot {recommended.Slot}.{value}";
        }
        else if ((object)index == null)
        {
            message = $"No parsed index is available. Panel {request.RequestedPanel} / Slot {request.RequestedSlot} cannot be checked yet.";
        }
        else if (flag4 && (object)recommended != null)
        {
            message = $"Panel {request.RequestedPanel} / Slot {request.RequestedSlot} is occupied. Recommended: Panel {recommended.Panel} / Slot {recommended.Slot}.{value}";
        }
        else if (flag4)
        {
            message = $"Every supported slot 0–3 is occupied. Review the occupancy matrix before preserving an experimental custom value.{value}";
        }
        else
        {
            message = $"Panel {request.RequestedPanel} / Slot {request.RequestedSlot} has no known parsed conflict.{value}";
        }
        return new SlotRecommendationResult(new SlotCoordinate(request.RequestedPanel, request.RequestedSlot, flag2), recommended, source.Where((SlotCoordinate item) => item != recommended).Take(5).ToArray(), list, flag4, flag2, index?.IsPartial ?? true, message);
    }

    private static bool AreMirrors(JsonReferenceIndexSnapshot? index, TransformationReference[] transformations)
    {
        if ((object)index == null)
        {
            return false;
        }
        if (transformations.Length < 2 || transformations.Select((TransformationReference item) => item.SourceBucket).Distinct<string>(StringComparer.OrdinalIgnoreCase).Count() < 2)
        {
            return false;
        }
        return (from item in transformations
                select index.Entries.FirstOrDefault((IndexedJsonEntry entry) => entry.Path.Equals(item.Path, StringComparison.OrdinalIgnoreCase) && entry.GroupName.Equals(item.GroupName, StringComparison.Ordinal) && entry.EntryName.Equals(item.EntryName, StringComparison.Ordinal))?.Value into value
                where value != null
                select Canonical(value).ToJsonString()).Distinct<string>(StringComparer.Ordinal).ToArray().Length == 1;
    }

    private static bool SameSupportContext(string? indexedSupport, string? requestedSupport)
    {
        if (string.IsNullOrWhiteSpace(requestedSupport))
        {
            return string.IsNullOrWhiteSpace(indexedSupport);
        }
        return requestedSupport.Equals(indexedSupport, StringComparison.OrdinalIgnoreCase);
    }

    private static int ClockwiseDistance(int requestedSlot, int candidateSlot)
    {
        int normalized = requestedSlot is >= MinimumSlot and <= MaximumSupportedSlot
            ? requestedSlot
            : MinimumSlot;
        return (candidateSlot - normalized + MaximumSupportedSlot + 1) % (MaximumSupportedSlot + 1);
    }

    private static JsonNode Canonical(JsonNode node)
    {
        if (node is JsonObject source)
        {
            JsonObject jsonObject = new JsonObject();
            {
                foreach (KeyValuePair<string, JsonNode> item in source.OrderBy<KeyValuePair<string, JsonNode>, string>((KeyValuePair<string, JsonNode> item) => item.Key, StringComparer.Ordinal))
                {
                    jsonObject[item.Key] = ((item.Value == null) ? null : Canonical(item.Value));
                }
                return jsonObject;
            }
        }
        if (node is JsonArray source2)
        {
            return new JsonArray(source2.Select((JsonNode item) => (item != null) ? Canonical(item) : null).ToArray());
        }
        return node.DeepClone();
    }
}
