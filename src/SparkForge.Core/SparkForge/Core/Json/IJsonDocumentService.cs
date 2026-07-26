using System;
using System.Text.Json.Nodes;

namespace SparkForge.Core.Json;

public interface IJsonDocumentService
{
    SparkForgeJsonDocument Load(ReadOnlySpan<byte> content);

    SparkForgeJsonDocument CreateNew();

    void InsertOrReplaceEntry(SparkForgeJsonDocument document, string groupName, string entryName, JsonNode? entryValue);

    string CreateUniqueEntryName(JsonObject group, string requestedName);

    bool IsEmptyShell(SparkForgeJsonDocument document);

    byte[] Serialize(SparkForgeJsonDocument document);

    bool ContainsEntry(SparkForgeJsonDocument document, JsonEntryAddress address);
}
