using System;
using System.Text.Json.Nodes;

namespace SparkForge.Core.Json;

public sealed class SparkForgeJsonDocument
{
    public JsonObject Root { get; }

    public JsonCharacterEncoding CharacterEncoding { get; }

    public bool HasByteOrderMark { get; }

    internal SparkForgeJsonDocument(JsonObject root, JsonCharacterEncoding characterEncoding, bool hasByteOrderMark)
    {
        Root = root ?? throw new ArgumentNullException("root");
        CharacterEncoding = characterEncoding;
        HasByteOrderMark = hasByteOrderMark;
    }
}
