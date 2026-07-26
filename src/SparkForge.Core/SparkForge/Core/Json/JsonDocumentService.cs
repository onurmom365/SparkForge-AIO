using System;
using System.Collections.Generic;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace SparkForge.Core.Json;

public sealed class JsonDocumentService : IJsonDocumentService
{
    private sealed record DetectedEncoding(Encoding Encoding, JsonCharacterEncoding CharacterEncoding, bool HasByteOrderMark, int PreambleLength);

    private static readonly UTF8Encoding StrictUtf8 = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);

    private static readonly UnicodeEncoding StrictUtf16Le = new UnicodeEncoding(bigEndian: false, byteOrderMark: false, throwOnInvalidBytes: true);

    private static readonly UnicodeEncoding StrictUtf16Be = new UnicodeEncoding(bigEndian: true, byteOrderMark: false, throwOnInvalidBytes: true);

    private static readonly JsonSerializerOptions SerializerOptions = new JsonSerializerOptions
    {
        WriteIndented = true
    };

    public SparkForgeJsonDocument Load(ReadOnlySpan<byte> content)
    {
        if (content.IsEmpty)
        {
            throw new JsonDocumentFormatException("The JSON input is empty.");
        }
        DetectedEncoding detectedEncoding = DetectEncoding(content);
        string json;
        try
        {
            json = detectedEncoding.Encoding.GetString(content.Slice(detectedEncoding.PreambleLength));
        }
        catch (DecoderFallbackException innerException)
        {
            throw new JsonDocumentFormatException($"The file is not valid {detectedEncoding.CharacterEncoding} text.", innerException);
        }
        JsonDocumentOptions jsonDocumentOptions = new JsonDocumentOptions
        {
            AllowTrailingCommas = false,
            CommentHandling = JsonCommentHandling.Disallow
        };
        try
        {
            using JsonDocument jsonDocument = JsonDocument.Parse(json, jsonDocumentOptions);
            if (jsonDocument.RootElement.ValueKind != JsonValueKind.Object)
            {
                throw new JsonDocumentFormatException("A ZeroSpark document root must be a JSON object.");
            }
            ValidateNoDuplicateProperties(jsonDocument.RootElement, "$");
        }
        catch (JsonException ex)
        {
            throw new JsonDocumentFormatException("The file is not valid JSON: " + ex.Message, ex);
        }
        return new SparkForgeJsonDocument((JsonNode.Parse(json, new JsonNodeOptions
        {
            PropertyNameCaseInsensitive = false
        }, jsonDocumentOptions) as JsonObject) ?? throw new JsonDocumentFormatException("A ZeroSpark document root must be a JSON object."), detectedEncoding.CharacterEncoding, detectedEncoding.HasByteOrderMark);
    }

    public SparkForgeJsonDocument CreateNew()
    {
        return new SparkForgeJsonDocument(new JsonObject { ["ZeroSparkVersion"] = 1 }, JsonCharacterEncoding.Utf8, hasByteOrderMark: false);
    }

    public void InsertOrReplaceEntry(SparkForgeJsonDocument document, string groupName, string entryName, JsonNode? entryValue)
    {
        ArgumentNullException.ThrowIfNull(document, "document");
        ArgumentException.ThrowIfNullOrWhiteSpace(groupName, "groupName");
        ArgumentException.ThrowIfNullOrWhiteSpace(entryName, "entryName");
        JsonObject jsonObject;
        if (!document.Root.TryGetPropertyValue(groupName, out JsonNode jsonNode))
        {
            jsonObject = new JsonObject();
            document.Root.Add(groupName, jsonObject);
        }
        else
        {
            if (!(jsonNode is JsonObject jsonObject2))
            {
                throw new InvalidOperationException("Group '" + groupName + "' exists but is not a JSON object. It was left unchanged.");
            }
            jsonObject = jsonObject2;
        }
        jsonObject[entryName] = entryValue?.DeepClone();
    }

    public string CreateUniqueEntryName(JsonObject group, string requestedName)
    {
        ArgumentNullException.ThrowIfNull(group, "group");
        ArgumentException.ThrowIfNullOrWhiteSpace(requestedName, "requestedName");
        if (!group.ContainsKey(requestedName))
        {
            return requestedName;
        }
        int num = 2;
        string text;
        while (true)
        {
            text = $"{requestedName}_{num}";
            if (!group.ContainsKey(text))
            {
                break;
            }
            num++;
        }
        return text;
    }

    public bool IsEmptyShell(SparkForgeJsonDocument document)
    {
        ArgumentNullException.ThrowIfNull(document, "document");
        if (document.Root.Count == 1)
        {
            return document.Root.ContainsKey("ZeroSparkVersion");
        }
        return false;
    }

    public byte[] Serialize(SparkForgeJsonDocument document)
    {
        ArgumentNullException.ThrowIfNull(document, "document");
        string s = document.Root.ToJsonString(SerializerOptions);
        byte[] bytes = GetEncoding(document.CharacterEncoding).GetBytes(s);
        if (!document.HasByteOrderMark)
        {
            return bytes;
        }
        byte[] preamble = GetPreamble(document.CharacterEncoding);
        byte[] array = new byte[preamble.Length + bytes.Length];
        preamble.CopyTo(array, 0);
        bytes.CopyTo(array, preamble.Length);
        return array;
    }

    public bool ContainsEntry(SparkForgeJsonDocument document, JsonEntryAddress address)
    {
        ArgumentNullException.ThrowIfNull(document, "document");
        ArgumentNullException.ThrowIfNull(address, "address");
        if (document.Root.TryGetPropertyValue(address.GroupName, out JsonNode jsonNode) && jsonNode is JsonObject jsonObject)
        {
            return jsonObject.ContainsKey(address.EntryName);
        }
        return false;
    }

    private static DetectedEncoding DetectEncoding(ReadOnlySpan<byte> content)
    {
        if (content.Length >= 3 && content[0] == 239 && content[1] == 187 && content[2] == 191)
        {
            return new DetectedEncoding(StrictUtf8, JsonCharacterEncoding.Utf8, HasByteOrderMark: true, 3);
        }
        if (content.Length >= 2 && content[0] == byte.MaxValue && content[1] == 254)
        {
            return new DetectedEncoding(StrictUtf16Le, JsonCharacterEncoding.Utf16LittleEndian, HasByteOrderMark: true, 2);
        }
        if (content.Length >= 2 && content[0] == 254 && content[1] == byte.MaxValue)
        {
            return new DetectedEncoding(StrictUtf16Be, JsonCharacterEncoding.Utf16BigEndian, HasByteOrderMark: true, 2);
        }
        if (content.Length >= 2 && content[0] != 0 && content[1] == 0)
        {
            return new DetectedEncoding(StrictUtf16Le, JsonCharacterEncoding.Utf16LittleEndian, HasByteOrderMark: false, 0);
        }
        if (content.Length >= 2 && content[0] == 0 && content[1] != 0)
        {
            return new DetectedEncoding(StrictUtf16Be, JsonCharacterEncoding.Utf16BigEndian, HasByteOrderMark: false, 0);
        }
        return new DetectedEncoding(StrictUtf8, JsonCharacterEncoding.Utf8, HasByteOrderMark: false, 0);
    }

    private static void ValidateNoDuplicateProperties(JsonElement element, string path)
    {
        if (element.ValueKind == JsonValueKind.Object)
        {
            HashSet<string> hashSet = new HashSet<string>(StringComparer.Ordinal);
            {
                foreach (JsonProperty item in element.EnumerateObject())
                {
                    if (!hashSet.Add(item.Name))
                    {
                        throw new JsonDocumentFormatException($"Duplicate JSON property '{item.Name}' was found at '{path}'. The document was not loaded for editing.");
                    }
                    ValidateNoDuplicateProperties(item.Value, path + "." + item.Name);
                }
                return;
            }
        }
        if (element.ValueKind != JsonValueKind.Array)
        {
            return;
        }
        int num = 0;
        foreach (JsonElement item2 in element.EnumerateArray())
        {
            ValidateNoDuplicateProperties(item2, $"{path}[{num}]");
            num++;
        }
    }

    private static Encoding GetEncoding(JsonCharacterEncoding encoding)
    {
        return encoding switch
        {
            JsonCharacterEncoding.Utf8 => StrictUtf8,
            JsonCharacterEncoding.Utf16LittleEndian => StrictUtf16Le,
            JsonCharacterEncoding.Utf16BigEndian => StrictUtf16Be,
            _ => throw new ArgumentOutOfRangeException("encoding", encoding, null),
        };
    }

    private static byte[] GetPreamble(JsonCharacterEncoding encoding)
    {
        return encoding switch
        {
            JsonCharacterEncoding.Utf8 => new byte[3] { 239, 187, 191 },
            JsonCharacterEncoding.Utf16LittleEndian => new byte[2] { 255, 254 },
            JsonCharacterEncoding.Utf16BigEndian => new byte[2] { 254, 255 },
            _ => throw new ArgumentOutOfRangeException("encoding", encoding, null),
        };
    }
}
