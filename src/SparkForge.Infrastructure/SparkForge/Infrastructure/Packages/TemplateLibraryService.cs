using System;
using System.CodeDom.Compiler;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using System.Text.RegularExpressions.Generated;
using System.Threading;
using System.Threading.Tasks;
using SparkForge.Core.Json;
using SparkForge.Core.Packages;
using SparkForge.Core.Persistence;
using SparkForge.Core.Schemas;

namespace SparkForge.Infrastructure.Packages;

public sealed class TemplateLibraryService : ITemplateLibraryService
{
    private readonly IBuiltInTemplateCatalog builtIns;

    private readonly IJsonDocumentService documents;

    private readonly IAtomicJsonFileWriter writer;

    public string UserTemplateDirectory { get; }

    public TemplateLibraryService(IBuiltInTemplateCatalog builtIns, IJsonDocumentService documents, IAtomicJsonFileWriter writer, string userTemplateDirectory)
    {
        this.builtIns = builtIns ?? throw new ArgumentNullException("builtIns");
        this.documents = documents ?? throw new ArgumentNullException("documents");
        this.writer = writer ?? throw new ArgumentNullException("writer");
        ArgumentException.ThrowIfNullOrWhiteSpace(userTemplateDirectory, "userTemplateDirectory");
        UserTemplateDirectory = Path.GetFullPath(userTemplateDirectory);
    }

    public async Task<IReadOnlyList<TemplateLibraryItem>> LoadAsync(CancellationToken cancellationToken = default(CancellationToken))
    {
        List<TemplateLibraryItem> output = new List<TemplateLibraryItem>
        {
            new TemplateLibraryItem("builtin-empty", "Empty JSON", IsBuiltIn: true, null, null, Array.Empty<string>(), Array.Empty<string>())
        };
        foreach (BuiltInTemplateDescriptor descriptor in builtIns.Templates)
        {
            TemplateDocumentResult result = await builtIns.CreateDocumentAsync(new PackageStarterSource(PackageStarterKind.BuiltInTemplate, descriptor.Id), cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
            output.Add(ToItem($"builtin-{descriptor.Id}", descriptor.DisplayName, builtIn: true, descriptor.Id, null, result));
        }
        if (!Directory.Exists(UserTemplateDirectory))
        {
            return output;
        }
        foreach (string path in Directory.EnumerateFiles(UserTemplateDirectory, "*.json", SearchOption.TopDirectoryOnly))
        {
            cancellationToken.ThrowIfCancellationRequested();
            try
            {
                TemplateDocumentResult result2 = await OpenPathAsync(path, cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
                output.Add(ToItem("user-" + Path.GetFileNameWithoutExtension(path), Path.GetFileNameWithoutExtension(path), builtIn: false, null, path, result2));
            }
            catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException || ex is JsonDocumentFormatException) ? 1 : 0) != 0)
            {
                output.Add(new TemplateLibraryItem("invalid-" + Path.GetFileNameWithoutExtension(path), "Invalid: " + Path.GetFileNameWithoutExtension(path), IsBuiltIn: false, null, path, Array.Empty<string>(), new global::_003C_003Ez__ReadOnlySingleElementList<string>("Template could not be loaded: " + ex.Message)));
            }
        }
        return output;
    }

    public async Task<TemplateDocumentResult> OpenAsync(TemplateLibraryItem item, CancellationToken cancellationToken = default(CancellationToken))
    {
        ArgumentNullException.ThrowIfNull(item, "item");
        if (item.IsBuiltIn)
        {
            return item.BuiltInId.HasValue ? (await builtIns.CreateDocumentAsync(new PackageStarterSource(PackageStarterKind.BuiltInTemplate, item.BuiltInId), cancellationToken).ConfigureAwait(continueOnCapturedContext: false)) : (await builtIns.CreateDocumentAsync(PackageStarterSource.Empty, cancellationToken).ConfigureAwait(continueOnCapturedContext: false));
        }
        return await OpenPathAsync(item.Path ?? throw new InvalidOperationException("The user template has no path."), cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
    }

    public async Task<TemplateLibraryItem> SaveUserAsync(string displayName, SparkForgeJsonDocument document, CancellationToken cancellationToken = default(CancellationToken))
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(displayName, "displayName");
        ArgumentNullException.ThrowIfNull(document, "document");
        string safeName = SafeName(displayName);
        string path = Path.Combine(UserTemplateDirectory, safeName + ".json");
        await WriteAsync(path, document.Root, cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
        TemplateDocumentResult result = await OpenPathAsync(path, cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
        return ToItem("user-" + safeName, displayName.Trim(), builtIn: false, null, path, result);
    }

    public async Task<TemplateLibraryItem> DuplicateUserAsync(TemplateLibraryItem item, string newDisplayName, CancellationToken cancellationToken = default(CancellationToken))
    {
        if (item.IsBuiltIn)
        {
            throw new InvalidOperationException("Built-in templates are immutable; open one and save it as a new user template instead.");
        }
        return await SaveUserAsync(newDisplayName, (await OpenAsync(item, cancellationToken).ConfigureAwait(continueOnCapturedContext: false)).Document, cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
    }

    public Task<bool> DeleteUserAsync(TemplateLibraryItem item, CancellationToken cancellationToken = default(CancellationToken))
    {
        ArgumentNullException.ThrowIfNull(item, "item");
        cancellationToken.ThrowIfCancellationRequested();
        if (item.IsBuiltIn || string.IsNullOrWhiteSpace(item.Path))
        {
            return Task.FromResult(result: false);
        }
        string fullPath = Path.GetFullPath(item.Path);
        if (!IsInside(fullPath, UserTemplateDirectory) || !File.Exists(fullPath))
        {
            return Task.FromResult(result: false);
        }
        File.Delete(fullPath);
        return Task.FromResult(result: true);
    }

    public async Task<TemplateLibraryItem> ImportAsync(string sourcePath, string? displayName = null, CancellationToken cancellationToken = default(CancellationToken))
    {
        TemplateDocumentResult templateDocumentResult = await OpenPathAsync(Path.GetFullPath(sourcePath), cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
        return await SaveUserAsync(string.IsNullOrWhiteSpace(displayName) ? Path.GetFileNameWithoutExtension(sourcePath) : displayName, templateDocumentResult.Document, cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
    }

    public async Task ExportAsync(TemplateLibraryItem item, string destinationPath, CancellationToken cancellationToken = default(CancellationToken))
    {
        TemplateDocumentResult templateDocumentResult = await OpenAsync(item, cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
        await WriteAsync(Path.GetFullPath(destinationPath), templateDocumentResult.Document.Root, cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
    }

    private async Task<TemplateDocumentResult> OpenPathAsync(string path, CancellationToken cancellationToken)
    {
        byte[] array = await File.ReadAllBytesAsync(Path.GetFullPath(path), cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
        SparkForgeJsonDocument sparkForgeJsonDocument = documents.Load(array);
        List<JsonEntryAddress> list = new List<JsonEntryAddress>();
        List<string> list2 = new List<string>();
        Visit(sparkForgeJsonDocument.Root, "$", list2);
        foreach (KeyValuePair<string, JsonNode> groupProperty in sparkForgeJsonDocument.Root.Where<KeyValuePair<string, JsonNode>>((KeyValuePair<string, JsonNode> item) => item.Key != "ZeroSparkVersion"))
        {
            if (!(groupProperty.Value is JsonObject source))
            {
                throw new JsonDocumentFormatException("Template group '" + groupProperty.Key + "' must be an object.");
            }
            list.AddRange(source.Select<KeyValuePair<string, JsonNode>, JsonEntryAddress>((KeyValuePair<string, JsonNode> entry) => new JsonEntryAddress(groupProperty.Key, entry.Key)));
        }
        return new TemplateDocumentResult(sparkForgeJsonDocument, Path.GetFileNameWithoutExtension(path), list, list2.Distinct<string>(StringComparer.Ordinal).ToArray());
    }

    private async Task WriteAsync(string path, JsonObject document, CancellationToken cancellationToken)
    {
        AtomicJsonWriteResult atomicJsonWriteResult = await writer.WriteAsync(new AtomicJsonWriteRequest(path, document.DeepClone(), File.Exists(path)), cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
        if (!atomicJsonWriteResult.Success)
        {
            throw new IOException("Template write failed (" + atomicJsonWriteResult.ErrorCode + "): " + atomicJsonWriteResult.ErrorMessage);
        }
    }

    private static TemplateLibraryItem ToItem(string id, string name, bool builtIn, BuiltInTemplateId? builtInId, string? path, TemplateDocumentResult result)
    {
        return new TemplateLibraryItem(id, name, builtIn, builtInId, path, FindActions(result.Document), result.PlaceholderWarnings);
    }

    private static string[] FindActions(SparkForgeJsonDocument document)
    {
        return document.Root.Where<KeyValuePair<string, JsonNode>>((KeyValuePair<string, JsonNode> item) => item.Key != "ZeroSparkVersion" && item.Value is JsonObject).SelectMany((KeyValuePair<string, JsonNode> item) => ((JsonObject)item.Value).Select<KeyValuePair<string, JsonNode>, string>((KeyValuePair<string, JsonNode> entry) => ZeroSparkActionSchemas.All.FirstOrDefault((ActionSchema schema) => schema.AcceptedJsonNames.Any((string name) => entry.Key.Equals(name, StringComparison.Ordinal) || entry.Key.StartsWith(name + "(", StringComparison.Ordinal) || entry.Key.StartsWith(name + "[", StringComparison.Ordinal)))?.CanonicalName ?? "Unknown")).Distinct<string>(StringComparer.Ordinal)
            .ToArray();
    }

    private static void Visit(JsonNode? node, string path, List<string> placeholders)
    {
        if (node is JsonValue jsonValue && jsonValue.TryGetValue<string>(out string value) && value.Contains("INPUT", StringComparison.OrdinalIgnoreCase))
        {
            placeholders.Add("Template placeholder remains at " + path + ".");
            return;
        }
        if (node is JsonObject jsonObject)
        {
            {
                foreach (KeyValuePair<string, JsonNode> item in jsonObject)
                {
                    Visit(item.Value, path + "." + item.Key, placeholders);
                }
                return;
            }
        }
        if (node is JsonArray jsonArray)
        {
            for (int i = 0; i < jsonArray.Count; i++)
            {
                Visit(jsonArray[i], $"{path}[{i}]", placeholders);
            }
        }
    }

    private static string SafeName(string name)
    {
        string text = InvalidFilenameCharacter().Replace(name.Trim(), "_").Trim(new char[2] { '.', ' ' });
        if (!string.IsNullOrWhiteSpace(text))
        {
            return text;
        }
        return "UserTemplate";
    }

    private static bool IsInside(string child, string parent)
    {
        string relativePath = Path.GetRelativePath(parent, child);
        if (!relativePath.StartsWith("..", StringComparison.Ordinal))
        {
            return !Path.IsPathRooted(relativePath);
        }
        return false;
    }

    [GeneratedCode("System.Text.RegularExpressions.Generator", "10.0.14.32716")]
    private static Regex InvalidFilenameCharacter()
    {
        return _003CRegexGenerator_g_003EFCE439B05DDE089CD1B2EF1E7336A90FEE38023ED9820C78EE4FF73BD44518BE1__InvalidFilenameCharacter_2.Instance;
    }
}
