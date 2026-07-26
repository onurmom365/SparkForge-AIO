using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;
using SparkForge.Core.Json;
using SparkForge.Core.Packages;

namespace SparkForge.Infrastructure.Packages;

public sealed class BuiltInTemplateCatalog : IBuiltInTemplateCatalog
{
    private static readonly BuiltInTemplateDescriptor[] Descriptors = new BuiltInTemplateDescriptor[11]
    {
        new BuiltInTemplateDescriptor(BuiltInTemplateId.CompleteClone, "Complete Clone", "SparkForge.Templates.Create_Clone_Character_-_Complete_Clone.json"),
        new BuiltInTemplateDescriptor(BuiltInTemplateId.Customize, "Customize", "SparkForge.Templates.Customize_Character.json"),
        new BuiltInTemplateDescriptor(BuiltInTemplateId.Transformation, "Transformation", "SparkForge.Templates.Transformation.json"),
        new BuiltInTemplateDescriptor(BuiltInTemplateId.TransformationWithRevert, "Transformation + Revert", "SparkForge.Templates.Transformation_With_Revert.json"),
        new BuiltInTemplateDescriptor(BuiltInTemplateId.TransformationChain, "Transformation Chain", "SparkForge.Templates.Transformation_Chain.json"),
        new BuiltInTemplateDescriptor(BuiltInTemplateId.ReciprocalFusion, "Reciprocal Fusion", "SparkForge.Templates.Fusion_-_Reciprocal_SetTransformation.json"),
        new BuiltInTemplateDescriptor(BuiltInTemplateId.AdditionalBlast, "Additional Blast", "SparkForge.Templates.Set_Additional_Blast.json"),
        new BuiltInTemplateDescriptor(BuiltInTemplateId.PersonalizeAttack, "Personalize Attack", "SparkForge.Templates.Personalize_Attack.json"),
        new BuiltInTemplateDescriptor(BuiltInTemplateId.CostumeUi, "Costume / UI", "SparkForge.Templates.Costume_UI.json"),
        new BuiltInTemplateDescriptor(BuiltInTemplateId.Audio, "Audio", "SparkForge.Templates.Audio.json"),
        new BuiltInTemplateDescriptor(BuiltInTemplateId.ExperimentalRenameOverride, "Experimental Rename Override", "SparkForge.Templates.Experimental_HitOrMiss_RenameOverride_Template.json")
    };

    private readonly IJsonDocumentService documentService;

    private readonly Assembly assembly;

    public IReadOnlyList<BuiltInTemplateDescriptor> Templates => Descriptors;

    public BuiltInTemplateCatalog(IJsonDocumentService documentService, Assembly? assembly = null)
    {
        this.documentService = documentService ?? throw new ArgumentNullException("documentService");
        this.assembly = assembly ?? typeof(BuiltInTemplateCatalog).Assembly;
    }

    public async Task<TemplateDocumentResult> CreateDocumentAsync(PackageStarterSource source, CancellationToken cancellationToken = default(CancellationToken))
    {
        ArgumentNullException.ThrowIfNull(source, "source");
        return source.Kind switch
        {
            PackageStarterKind.EmptyZeroSparkDocument => CreateEmpty(),
            PackageStarterKind.BuiltInTemplate => await CreateFromBuiltInAsync(source.TemplateId ?? throw new ArgumentException("A built-in template ID is required.", "source"), cancellationToken).ConfigureAwait(continueOnCapturedContext: false),
            PackageStarterKind.CopiedExistingDocument => await CreateFromExistingAsync(source.ExistingDocumentPath ?? throw new ArgumentException("An existing document path is required.", "source"), cancellationToken).ConfigureAwait(continueOnCapturedContext: false),
            _ => throw new ArgumentOutOfRangeException("source", source.Kind, null),
        };
    }

    private TemplateDocumentResult CreateEmpty()
    {
        return new TemplateDocumentResult(documentService.CreateNew(), "Empty ZeroSpark JSON", Array.Empty<JsonEntryAddress>(), Array.Empty<string>());
    }

    private async Task<TemplateDocumentResult> CreateFromBuiltInAsync(BuiltInTemplateId id, CancellationToken cancellationToken)
    {
        BuiltInTemplateDescriptor descriptor = Descriptors.Single((BuiltInTemplateDescriptor item) => item.Id == id);
        TemplateDocumentResult result;
        await using (Stream stream = assembly.GetManifestResourceStream(descriptor.ResourceName) ?? throw new InvalidOperationException("Embedded template '" + descriptor.ResourceName + "' is unavailable."))
        {
            using MemoryStream memory = new MemoryStream();
            await stream.CopyToAsync(memory, cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
            SparkForgeJsonDocument source = documentService.Load(memory.ToArray());
            result = InsertTemplate(source, descriptor.DisplayName);
        }
        return result;
    }

    private async Task<TemplateDocumentResult> CreateFromExistingAsync(string path, CancellationToken cancellationToken)
    {
        string fullPath = Path.GetFullPath(path);
        byte[] array = await File.ReadAllBytesAsync(fullPath, cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
        SparkForgeJsonDocument source = documentService.Load(array);
        return InsertTemplate(source, "Copied " + Path.GetFileName(fullPath));
    }

    private TemplateDocumentResult InsertTemplate(SparkForgeJsonDocument source, string displayName)
    {
        SparkForgeJsonDocument sparkForgeJsonDocument = documentService.CreateNew();
        List<JsonEntryAddress> list = new List<JsonEntryAddress>();
        foreach (KeyValuePair<string, JsonNode> item in source.Root)
        {
            if (item.Key == "ZeroSparkVersion")
            {
                continue;
            }
            foreach (KeyValuePair<string, JsonNode> item2 in (item.Value as JsonObject) ?? throw new JsonDocumentFormatException("Template group '" + item.Key + "' must be a JSON object."))
            {
                documentService.InsertOrReplaceEntry(sparkForgeJsonDocument, item.Key, item2.Key, item2.Value);
                list.Add(new JsonEntryAddress(item.Key, item2.Key));
            }
        }
        string[] placeholderWarnings = FindPlaceholders(sparkForgeJsonDocument.Root);
        return new TemplateDocumentResult(sparkForgeJsonDocument, displayName, list, placeholderWarnings);
    }

    private static string[] FindPlaceholders(JsonNode node)
    {
        List<string> list = new List<string>();
        Visit(node, "$", list);
        return list.Distinct<string>(StringComparer.Ordinal).ToArray();
    }

    private static void Visit(JsonNode? node, string path, ICollection<string> warnings)
    {
        if (!(node is JsonObject jsonObject))
        {
            if (!(node is JsonArray jsonArray))
            {
                if (node is JsonValue jsonValue && jsonValue.TryGetValue<string>(out string value) && value.Contains("INPUT", StringComparison.OrdinalIgnoreCase))
                {
                    warnings.Add("Template placeholder remains at " + path + ".");
                }
                return;
            }
            JsonArray jsonArray2 = jsonArray;
            for (int i = 0; i < jsonArray2.Count; i++)
            {
                Visit(jsonArray2[i], $"{path}[{i}]", warnings);
            }
            return;
        }
        foreach (KeyValuePair<string, JsonNode> item in jsonObject)
        {
            string text = path + "." + item.Key;
            if (item.Key.Contains("INPUT", StringComparison.OrdinalIgnoreCase))
            {
                warnings.Add("Template placeholder remains at " + text + ".");
            }
            Visit(item.Value, text, warnings);
        }
    }
}
