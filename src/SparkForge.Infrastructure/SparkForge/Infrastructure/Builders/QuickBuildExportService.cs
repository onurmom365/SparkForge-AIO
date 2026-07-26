using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using SparkForge.Core.Contracts;
using SparkForge.Core.Json;
using SparkForge.Core.Packages;
using SparkForge.Core.Persistence;

namespace SparkForge.Infrastructure.Builders;

public sealed class QuickBuildExportService : IQuickBuildExportService
{
    private static readonly JsonSerializerOptions PreviewJsonOptions = new JsonSerializerOptions
    {
        WriteIndented = true
    };

    private readonly IJsonDocumentService documents;

    private readonly IJsonWritePipeline writer;

    private readonly ISchemaActionBuilderService builders;

    private readonly IPackageRoutingService routing;

    private readonly IPackageCreationService packages;

    private readonly IJsonFilesRegistrationService registrations;

    public QuickBuildExportService(IJsonDocumentService documents, IJsonWritePipeline writer, ISchemaActionBuilderService builders, IPackageRoutingService routing, IPackageCreationService packages, IJsonFilesRegistrationService registrations)
    {
        this.documents = documents ?? throw new ArgumentNullException("documents");
        this.writer = writer ?? throw new ArgumentNullException("writer");
        this.builders = builders ?? throw new ArgumentNullException("builders");
        this.routing = routing ?? throw new ArgumentNullException("routing");
        this.packages = packages ?? throw new ArgumentNullException("packages");
        this.registrations = registrations ?? throw new ArgumentNullException("registrations");
    }

    public async Task<QuickBuildExportPreview> PreviewAsync(QuickBuildSession session, QuickBuildExportRequest request, CancellationToken cancellationToken = default(CancellationToken))
    {
        ArgumentNullException.ThrowIfNull(session, "session");
        ArgumentNullException.ThrowIfNull(request, "request");
        cancellationToken.ThrowIfCancellationRequested();
        List<string> warnings = new List<string>();
        List<string> errors = new List<string>();
        List<string> operations = new List<string>();
        BuilderPreview generated = session.GeneratedPreview;
        if ((object)generated == null)
        {
            errors.Add("Generate a valid Quick Build preview before export.");
        }
        else if (!generated.IsValid)
        {
            errors.AddRange(generated.Errors);
        }
        string jsonPath = string.Empty;
        PackageCreationPreview packagePreview = null;
        JsonFilesRegistrationPreview registrationPreview = null;
        SparkForgeJsonDocument document;
        try
        {
            string fileName = NormalizeJsonFileName(request.JsonFileName, request.PackageName);
            switch (request.Kind)
            {
                case QuickBuildExportKind.UnverumPackage:
                    {
                        PackageOutputProfile selectedOutputProfile = routing.CreateProfiles(request.Settings).Single((PackageOutputProfile item) => item.Mode == PackageOutputMode.Unverum);
                        PackageCreationRequest request2 = new PackageCreationRequest(
                            request.PackageName,
                            PackageOutputMode.Unverum,
                            selectedOutputProfile,
                            fileName,
                            request.Destination,
                            PackageStarterSource.Empty,
                            RegisterWithJsonFiles: false,
                            request.ConfirmOverwriteExisting ? PackageOverwritePolicy.ReplaceJsonOnly : PackageOverwritePolicy.Reject,
                            AllowExistingEmptyPackageFolder: false,
                            OpenProjectAutomatically: false);
                        packagePreview = await packages.PreviewAsync(request2, cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
                        jsonPath = packagePreview.ProposedJsonPath;
                        warnings.AddRange(packagePreview.Warnings);
                        errors.AddRange(packagePreview.Errors);
                        operations.AddRange(packagePreview.Operations);
                        document = SeedDocument(session);
                        break;
                    }
                case QuickBuildExportKind.ExistingJson:
                    {
                        jsonPath = Path.GetFullPath(request.Destination);
                        if (!File.Exists(jsonPath))
                        {
                            errors.Add("The existing JSON destination does not exist.");
                            document = documents.CreateNew();
                            break;
                        }
                        IJsonDocumentService jsonDocumentService = documents;
                        SparkForgeJsonDocument sparkForgeJsonDocument3 = jsonDocumentService.Load(await File.ReadAllBytesAsync(jsonPath, cancellationToken).ConfigureAwait(continueOnCapturedContext: false));
                        if (IsAttachedSource(session, jsonPath))
                        {
                            if (!string.IsNullOrWhiteSpace(session.OriginalSourceJson) && !JsonSemanticComparer.AreEquivalent(sparkForgeJsonDocument3.Root, documents.Load(Encoding.UTF8.GetBytes(session.OriginalSourceJson)).Root))
                            {
                                errors.Add("The source JSON changed outside SparkForge after it was imported. Reimport it before updating the original file.");
                                document = sparkForgeJsonDocument3;
                            }
                            else
                            {
                                document = SeedDocument(session);
                                operations.Add("Apply the visual-graph draft to its losslessly preserved source document.");
                            }
                        }
                        else
                        {
                            document = sparkForgeJsonDocument3;
                        }
                        operations.Add("Load and preserve existing JSON: " + jsonPath);
                        operations.Add("Create a timestamped backup before atomic replacement.");
                        break;
                    }
                case QuickBuildExportKind.StandaloneJson:
                    jsonPath = EnsureJsonDestination(request.Destination);
                    document = SeedDocument(session);
                    operations.Add("Create standalone JSON: " + jsonPath);
                    break;
                case QuickBuildExportKind.DirectZeroSpark:
                    {
                        jsonPath = Path.Combine(Path.GetFullPath(request.Destination), fileName);
                        SparkForgeJsonDocument sparkForgeJsonDocument;
                        if (session.SourceDocument != null)
                        {
                            sparkForgeJsonDocument = SeedDocument(session);
                        }
                        else
                        {
                            SparkForgeJsonDocument sparkForgeJsonDocument2;
                            if (File.Exists(jsonPath))
                            {
                                IJsonDocumentService jsonDocumentService = documents;
                                sparkForgeJsonDocument2 = jsonDocumentService.Load(await File.ReadAllBytesAsync(jsonPath, cancellationToken).ConfigureAwait(continueOnCapturedContext: false));
                            }
                            else
                            {
                                sparkForgeJsonDocument2 = documents.CreateNew();
                            }
                            sparkForgeJsonDocument = sparkForgeJsonDocument2;
                        }
                        document = sparkForgeJsonDocument;
                        operations.Add("Write Direct ZeroSpark JSON: " + jsonPath);
                        if (request.RegisterDirectJson)
                        {
                            if (string.IsNullOrWhiteSpace(request.Settings.JsonFilesPath))
                            {
                                errors.Add("JsonFiles.json must be configured for Direct registration.");
                                break;
                            }
                            registrationPreview = await registrations.PreviewAsync(request.Settings.JsonFilesPath, fileName, request.RegistrationSection, cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
                            warnings.AddRange(registrationPreview.Warnings);
                            errors.AddRange(registrationPreview.Errors);
                            operations.Add("Register '" + Path.GetFileNameWithoutExtension(fileName) + "' in JsonFiles.json after the JSON is verified.");
                        }
                        break;
                    }
                case QuickBuildExportKind.CustomFolder:
                    {
                        jsonPath = Path.Combine(Path.GetFullPath(request.Destination), fileName);
                        SparkForgeJsonDocument sparkForgeJsonDocument;
                        if (session.SourceDocument != null)
                        {
                            sparkForgeJsonDocument = SeedDocument(session);
                        }
                        else
                        {
                            SparkForgeJsonDocument sparkForgeJsonDocument2;
                            if (File.Exists(jsonPath))
                            {
                                IJsonDocumentService jsonDocumentService = documents;
                                sparkForgeJsonDocument2 = jsonDocumentService.Load(await File.ReadAllBytesAsync(jsonPath, cancellationToken).ConfigureAwait(continueOnCapturedContext: false));
                            }
                            else
                            {
                                sparkForgeJsonDocument2 = documents.CreateNew();
                            }
                            sparkForgeJsonDocument = sparkForgeJsonDocument2;
                        }
                        document = sparkForgeJsonDocument;
                        operations.Add("Write custom-folder JSON: " + jsonPath);
                        break;
                    }
                default:
                    throw new ArgumentOutOfRangeException("request", request.Kind, "Unknown export kind.");
            }
        }
        catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException || ex is ArgumentException || ex is JsonDocumentFormatException) ? 1 : 0) != 0)
        {
            errors.Add(ex.Message);
            document = documents.CreateNew();
        }
        JsonEntryAddress[] requiredEntries = generated?.Entries.Select((BuiltActionEntry item) => new JsonEntryAddress(item.GroupName, item.EntryName)).ToArray() ?? Array.Empty<JsonEntryAddress>();
        if ((object)generated != null && generated.IsValid)
        {
            builders.Apply(document, generated);
            warnings.AddRange(generated.Warnings);
            operations.Add($"Apply {generated.Entries.Count} generated entr{((generated.Entries.Count == 1) ? "y" : "ies")} through the shared DOM.");
            operations.Add("Reopen and semantically verify the final JSON.");
        }
        if (IsInside(request.Settings.GameRoot, jsonPath))
        {
            warnings.Add("The destination is inside the configured live game tree and requires explicit confirmation.");
        }
        return new QuickBuildExportPreview(request, jsonPath, document, requiredEntries, document.Root.ToJsonString(PreviewJsonOptions), operations, warnings.Distinct<string>(StringComparer.Ordinal).ToArray(), errors.Distinct<string>(StringComparer.Ordinal).ToArray(), packagePreview, registrationPreview);
    }

    public async Task<QuickBuildExportResult> ExportAsync(QuickBuildSession session, QuickBuildExportPreview confirmedPreview, CancellationToken cancellationToken = default(CancellationToken))
    {
        ArgumentNullException.ThrowIfNull(session, "session");
        ArgumentNullException.ThrowIfNull(confirmedPreview, "confirmedPreview");
        if (!confirmedPreview.IsValid)
        {
            return Failed("The export preview is invalid.", confirmedPreview.Warnings);
        }
        if (IsInside(confirmedPreview.Request.Settings.GameRoot, confirmedPreview.JsonDestinationPath) && !confirmedPreview.Request.ConfirmLiveWrite)
        {
            return Failed("A live game-tree destination requires explicit confirmation.", confirmedPreview.Warnings);
        }
        if (confirmedPreview.Request.Kind == QuickBuildExportKind.UnverumPackage)
        {
            if ((object)confirmedPreview.PackagePreview == null)
            {
                return Failed("The Unverum package preview is missing.", confirmedPreview.Warnings);
            }
            if (confirmedPreview.Request.ConfirmOverwriteExisting)
            {
                JsonWriteResult replacement = await writer.WriteAsync(
                    new JsonWriteRequest(
                        confirmedPreview.JsonDestinationPath,
                        confirmedPreview.MergedDocument,
                        confirmedPreview.RequiredEntries,
                        confirmedPreview.Warnings,
                        AllowVerifiedEmptyShell: false,
                        CreateBackup: false),
                    cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
                if (!replacement.Success)
                {
                    return Failed("The approved package JSON update failed without reporting success: " + replacement.ErrorDetails?.Message, confirmedPreview.Warnings, confirmedPreview.JsonDestinationPath, replacement.BackupPath);
                }
                session.MarkExported();
                return new QuickBuildExportResult(
                    Success: true,
                    PartialSuccess: false,
                    "The existing Unverum package JSON was updated and verified. Its mod.json and all other package files were preserved.",
                    replacement.Destination,
                    confirmedPreview.PackagePreview.ProposedPackageRoot,
                    confirmedPreview.PackagePreview.ProposedModJsonPath,
                    replacement.BackupPath,
                    null,
                    confirmedPreview.Warnings);
            }
            PackageCreationResult package = await packages.CreateAsync(confirmedPreview.PackagePreview.Request, confirmedPreview.PackagePreview, confirmedPreview.Request.ConfirmLiveWrite, cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
            if (!package.PackageCreated || package.JsonPath == null)
            {
                return new QuickBuildExportResult(Success: false, package.PackageCreated, package.Message, package.JsonPath, package.PackageRoot, package.ModJsonPath, null, package.Registration, package.Warnings);
            }
            JsonWriteResult jsonWriteResult = await writer.WriteAsync(new JsonWriteRequest(package.JsonPath, confirmedPreview.MergedDocument, confirmedPreview.RequiredEntries, confirmedPreview.Warnings, AllowVerifiedEmptyShell: false, CreateBackup: false), cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
            if (!jsonWriteResult.Success)
            {
                return new QuickBuildExportResult(Success: false, PartialSuccess: true, "The package exists, but generated JSON verification failed: " + jsonWriteResult.ErrorDetails?.Message, package.JsonPath, package.PackageRoot, package.ModJsonPath, jsonWriteResult.BackupPath, null, confirmedPreview.Warnings);
            }
            session.MarkExported();
            return new QuickBuildExportResult(Success: true, PartialSuccess: false, "The complete Unverum package and generated JSON were written and verified.", package.JsonPath, package.PackageRoot, package.ModJsonPath, jsonWriteResult.BackupPath, null, confirmedPreview.Warnings);
        }
        JsonWriteResult result = await writer.WriteAsync(new JsonWriteRequest(confirmedPreview.JsonDestinationPath, confirmedPreview.MergedDocument, confirmedPreview.RequiredEntries, confirmedPreview.Warnings), cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
        if (!result.Success)
        {
            return Failed("JSON export failed without reporting success: " + result.ErrorDetails?.Message, confirmedPreview.Warnings, confirmedPreview.JsonDestinationPath, result.BackupPath);
        }
        JsonFilesRegistrationResult jsonFilesRegistrationResult = null;
        if (confirmedPreview.Request.Kind == QuickBuildExportKind.DirectZeroSpark && confirmedPreview.Request.RegisterDirectJson && (object)confirmedPreview.RegistrationPreview != null)
        {
            jsonFilesRegistrationResult = await registrations.RegisterAsync(confirmedPreview.RegistrationPreview, cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
            if (!jsonFilesRegistrationResult.Success)
            {
                session.MarkExported();
                return new QuickBuildExportResult(Success: false, PartialSuccess: true, "The JSON is verified, but registration failed: " + jsonFilesRegistrationResult.Message, result.Destination, null, null, result.BackupPath, jsonFilesRegistrationResult, confirmedPreview.Warnings);
            }
        }
        session.MarkExported();
        return new QuickBuildExportResult(Success: true, PartialSuccess: false, "Quick Build JSON was written and verified.", result.Destination, null, null, result.BackupPath, jsonFilesRegistrationResult, confirmedPreview.Warnings);
    }

    private static QuickBuildExportResult Failed(string message, IReadOnlyList<string> warnings, string? jsonPath = null, string? backupPath = null)
    {
        return new QuickBuildExportResult(Success: false, PartialSuccess: false, message, jsonPath, null, null, backupPath, null, warnings);
    }

    private static string NormalizeJsonFileName(string requested, string packageName)
    {
        string text = Path.GetFileName((string.IsNullOrWhiteSpace(requested) ? packageName : requested).Trim());
        if (!text.EndsWith(".json", StringComparison.OrdinalIgnoreCase))
        {
            text += ".json";
        }
        if (text.Equals("mod.json", StringComparison.OrdinalIgnoreCase) || text.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
        {
            throw new ArgumentException("Choose a valid JSON filename other than mod.json.", "requested");
        }
        return text;
    }

    private static string EnsureJsonDestination(string requested)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(requested, "requested");
        string fullPath = Path.GetFullPath(requested);
        if (!fullPath.EndsWith(".json", StringComparison.OrdinalIgnoreCase))
        {
            throw new ArgumentException("A standalone export destination must end in .json.", "requested");
        }
        return fullPath;
    }

    private static bool IsInside(string? root, string? path)
    {
        if (string.IsNullOrWhiteSpace(root) || string.IsNullOrWhiteSpace(path))
        {
            return false;
        }
        string value = Path.GetFullPath(root).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
        return Path.GetFullPath(path).StartsWith(value, StringComparison.OrdinalIgnoreCase);
    }

    private SparkForgeJsonDocument SeedDocument(QuickBuildSession session)
    {
        if (session.SourceDocument != null)
        {
            return documents.Load(documents.Serialize(session.SourceDocument));
        }
        return documents.CreateNew();
    }

    private static bool IsAttachedSource(QuickBuildSession session, string path)
    {
        if (session.SourceDocument != null && !string.IsNullOrWhiteSpace(session.SourcePath))
        {
            return Path.GetFullPath(session.SourcePath).Equals(Path.GetFullPath(path), StringComparison.OrdinalIgnoreCase);
        }
        return false;
    }
}
