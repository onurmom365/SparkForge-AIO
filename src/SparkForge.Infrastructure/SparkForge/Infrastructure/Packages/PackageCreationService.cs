using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;
using SparkForge.Core.Json;
using SparkForge.Core.Packages;
using SparkForge.Core.Persistence;
using SparkForge.Core.Projects;

namespace SparkForge.Infrastructure.Packages;

public sealed class PackageCreationService : IPackageCreationService
{
    private sealed record RollbackResult(bool Attempted, bool Succeeded);

    private readonly IPackageRoutingService routing;

    private readonly IBuiltInTemplateCatalog templates;

    private readonly IModManifestService manifests;

    private readonly IJsonWritePipeline zeroSparkWriter;

    private readonly IAtomicJsonFileWriter atomicJsonWriter;

    private readonly IJsonFilesRegistrationService registrations;

    private readonly IMirrorClassificationService mirrors;

    private readonly IJsonDocumentService documentService;

    private readonly IProjectLifecycleService lifecycle;

    private readonly IPackageFileSystem fileSystem;

    public PackageCreationService(IPackageRoutingService routing, IBuiltInTemplateCatalog templates, IModManifestService manifests, IJsonWritePipeline zeroSparkWriter, IAtomicJsonFileWriter atomicJsonWriter, IJsonFilesRegistrationService registrations, IMirrorClassificationService mirrors, IJsonDocumentService documentService, IProjectLifecycleService lifecycle, IPackageFileSystem? fileSystem = null)
    {
        this.routing = routing ?? throw new ArgumentNullException("routing");
        this.templates = templates ?? throw new ArgumentNullException("templates");
        this.manifests = manifests ?? throw new ArgumentNullException("manifests");
        this.zeroSparkWriter = zeroSparkWriter ?? throw new ArgumentNullException("zeroSparkWriter");
        this.atomicJsonWriter = atomicJsonWriter ?? throw new ArgumentNullException("atomicJsonWriter");
        this.registrations = registrations ?? throw new ArgumentNullException("registrations");
        this.mirrors = mirrors ?? throw new ArgumentNullException("mirrors");
        this.documentService = documentService ?? throw new ArgumentNullException("documentService");
        this.lifecycle = lifecycle ?? throw new ArgumentNullException("lifecycle");
        this.fileSystem = fileSystem ?? new PhysicalPackageFileSystem();
    }

    public async Task<PackageCreationPreview> PreviewAsync(PackageCreationRequest request, CancellationToken cancellationToken = default(CancellationToken))
    {
        ArgumentNullException.ThrowIfNull(request, "request");
        PackageCreationPreview preview = routing.BuildPreview(request);
        List<string> warnings = preview.Warnings.ToList();
        List<string> errors = preview.Errors.ToList();
        TemplateDocumentResult template = null;
        try
        {
            template = await templates.CreateDocumentAsync(request.StarterSource ?? PackageStarterSource.Empty, cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
        }
        catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException || ex is JsonDocumentFormatException || ex is InvalidOperationException || ex is ArgumentException) ? 1 : 0) != 0)
        {
            errors.Add("Starter document is invalid or unavailable: " + ex.Message);
        }
        MirrorClassificationResult mirror = preview.MirrorStatus;
        if ((object)template != null)
        {
            warnings.AddRange(template.PlaceholderWarnings);
            try
            {
                mirror = await mirrors.ClassifyAsync(Path.GetFileName(preview.ProposedJsonPath), documentService.Serialize(template.Document), routing.FindMirrorCandidates(preview), cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
            }
            catch (Exception ex2) when (((ex2 is IOException || ex2 is UnauthorizedAccessException || ex2 is JsonDocumentFormatException) ? 1 : 0) != 0)
            {
                mirror = new MirrorClassificationResult(MirrorClassification.Unknown, "Mirror classification could not complete: " + ex2.Message);
            }
        }
        if (preview.ProposedModJsonPath != null && !string.IsNullOrWhiteSpace(preview.SanitizedPackageName))
        {
            ModManifestPreview modManifestPreview = manifests.CreateNeutralManifest(preview.SanitizedPackageName);
            if (!modManifestPreview.Validation.IsValid)
            {
                errors.AddRange(modManifestPreview.Validation.Errors.Select((string error) => "mod.json: " + error));
            }
            warnings.AddRange(modManifestPreview.Validation.Warnings.Select((string warning) => "mod.json: " + warning));
        }
        JsonFilesRegistrationPreview jsonFilesRegistrationPreview = null;
        if (preview.ProposedJsonFilesPath != null)
        {
            jsonFilesRegistrationPreview = await registrations.PreviewAsync(preview.ProposedJsonFilesPath, Path.GetFileName(preview.ProposedJsonPath), "Default", cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
            warnings.AddRange(jsonFilesRegistrationPreview.Warnings);
            errors.AddRange(jsonFilesRegistrationPreview.Errors);
        }
        return preview with
        {
            RegistrationPreview = jsonFilesRegistrationPreview,
            Warnings = warnings.Distinct<string>(StringComparer.Ordinal).ToArray(),
            Errors = errors.Distinct<string>(StringComparer.Ordinal).ToArray(),
            MirrorStatus = mirror,
            TemplateName = (template?.DisplayName ?? preview.TemplateName),
            PlaceholderWarnings = (template?.PlaceholderWarnings ?? Array.Empty<string>()),
            IsValid = (preview.IsValid && errors.Count == 0)
        };
    }

    public async Task<PackageCreationResult> CreateAsync(PackageCreationRequest request, PackageCreationPreview confirmedPreview, bool allowLiveGameDestination = false, CancellationToken cancellationToken = default(CancellationToken))
    {
        ArgumentNullException.ThrowIfNull(request, "request");
        ArgumentNullException.ThrowIfNull(confirmedPreview, "confirmedPreview");
        PackageCreationPreview currentPreview = await PreviewAsync(request, cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
        if (!HasSameDestination(confirmedPreview, currentPreview))
        {
            return Failure(PackageTransactionStatus.Collision, "The destination changed after preview. Review a fresh preview before creating.", currentPreview);
        }
        if (!currentPreview.IsValid)
        {
            return Failure((currentPreview.CollisionState == PackageCollisionState.None) ? PackageTransactionStatus.PreviewInvalid : PackageTransactionStatus.Collision, "The package preview is invalid.", currentPreview);
        }
        if (currentPreview.DestinationSafety == DestinationSafety.LiveGameTree && !allowLiveGameDestination)
        {
            return Failure(PackageTransactionStatus.UserCancelled, "Explicit live-game destination confirmation is required.", currentPreview);
        }
        TemplateDocumentResult template;
        try
        {
            template = await templates.CreateDocumentAsync(request.StarterSource ?? PackageStarterSource.Empty, cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
        }
        catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException || ex is JsonDocumentFormatException || ex is InvalidOperationException || ex is ArgumentException) ? 1 : 0) != 0)
        {
            return Failure(PackageTransactionStatus.JsonValidationFailure, "Starter document could not be created: " + ex.Message, currentPreview);
        }
        string path = ((currentPreview.ProposedPackageRoot != null) ? Path.GetDirectoryName(currentPreview.ProposedPackageRoot) : Path.GetDirectoryName(currentPreview.ProposedJsonPath));
        string stagingPath = Path.Combine(path, $".{currentPreview.SanitizedPackageName}.{Guid.NewGuid():N}.sparkforge-staging");
        string stageJsonPath = ((currentPreview.ProposedPackageRoot != null) ? Path.Combine(stagingPath, Path.GetRelativePath(currentPreview.ProposedPackageRoot, currentPreview.ProposedJsonPath)) : Path.Combine(stagingPath, Path.GetFileName(currentPreview.ProposedJsonPath)));
        string stageManifestPath = ((currentPreview.ProposedModJsonPath == null) ? null : ((currentPreview.ProposedPackageRoot != null) ? Path.Combine(stagingPath, Path.GetRelativePath(currentPreview.ProposedPackageRoot, currentPreview.ProposedModJsonPath)) : Path.Combine(stagingPath, "mod.json")));
        List<string> committedPaths = new List<string>();
        bool removedExistingEmptyFolder = false;
        try
        {
            fileSystem.CreateDirectory(stagingPath);
            JsonWriteResult jsonWriteResult = await zeroSparkWriter.WriteAsync(new JsonWriteRequest(stageJsonPath, template.Document, template.RequiredEntries, template.PlaceholderWarnings, template.RequiredEntries.Count == 0), cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
            if (!jsonWriteResult.Success)
            {
                TryDeleteStaging(stagingPath);
                return Failure(PackageTransactionStatus.JsonValidationFailure, jsonWriteResult.ErrorDetails?.Message ?? "The staged ZeroSpark JSON did not verify.", currentPreview, rollbackAttempted: false, rollbackSucceeded: false, fileSystem.DirectoryExists(stagingPath) ? stagingPath : null);
            }
            if (stageManifestPath != null)
            {
                ModManifestPreview modManifestPreview = manifests.CreateNeutralManifest(currentPreview.SanitizedPackageName);
                if (!modManifestPreview.Validation.IsValid)
                {
                    TryDeleteStaging(stagingPath);
                    return Failure(PackageTransactionStatus.ManifestValidationFailure, string.Join(" ", modManifestPreview.Validation.Errors), currentPreview, rollbackAttempted: false, rollbackSucceeded: false, fileSystem.DirectoryExists(stagingPath) ? stagingPath : null);
                }
                AtomicJsonWriteResult atomicJsonWriteResult = await atomicJsonWriter.WriteAsync(new AtomicJsonWriteRequest(stageManifestPath, modManifestPreview.Document, CreateBackup: false, OverwriteExisting: false), cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
                if (!atomicJsonWriteResult.Success)
                {
                    TryDeleteStaging(stagingPath);
                    return Failure(PackageTransactionStatus.StagingFailure, atomicJsonWriteResult.ErrorMessage ?? "The staged mod.json could not be written and verified.", currentPreview, rollbackAttempted: false, rollbackSucceeded: false, fileSystem.DirectoryExists(stagingPath) ? stagingPath : null);
                }
            }
            VerifyStagedLayout(stageJsonPath, stageManifestPath, template.Document);
            PackageCreationPreview packageCreationPreview = routing.BuildPreview(request);
            if (!string.Equals(currentPreview.CollisionToken, packageCreationPreview.CollisionToken, StringComparison.Ordinal))
            {
                TryDeleteStaging(stagingPath);
                return Failure(PackageTransactionStatus.Collision, "The destination collision state changed while staging. Nothing was committed.", packageCreationPreview, rollbackAttempted: false, rollbackSucceeded: false, fileSystem.DirectoryExists(stagingPath) ? stagingPath : null);
            }
            if (currentPreview.ProposedPackageRoot != null)
            {
                if (request.OverwritePolicy == PackageOverwritePolicy.ReplaceJsonOnly && fileSystem.FileExists(currentPreview.ProposedJsonPath))
                {
                    JsonWriteResult replacement = await zeroSparkWriter.WriteAsync(
                        new JsonWriteRequest(currentPreview.ProposedJsonPath, template.Document, template.RequiredEntries, template.PlaceholderWarnings, template.RequiredEntries.Count == 0, CreateBackup: false),
                        cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
                    if (!replacement.Success)
                    {
                        throw new IOException(replacement.ErrorDetails?.Message ?? "The approved package JSON replacement failed.");
                    }
                    TryDeleteStaging(stagingPath);
                }
                else
                {
                    if (currentPreview.CollisionState == PackageCollisionState.ExistingEmptyPackageFolder)
                    {
                        fileSystem.DeleteDirectory(currentPreview.ProposedPackageRoot, recursive: false);
                        removedExistingEmptyFolder = true;
                    }
                    fileSystem.MoveDirectory(stagingPath, currentPreview.ProposedPackageRoot);
                    committedPaths.Add(currentPreview.ProposedPackageRoot);
                }
            }
            else
            {
                await CommitDirectFilesAsync(request, template, stageJsonPath, stageManifestPath, currentPreview, committedPaths, cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
                TryDeleteStaging(stagingPath);
            }
            VerifyFinalLayout(currentPreview, template.Document);
        }
        catch (OperationCanceledException)
        {
            RollbackResult rollbackResult = RollBack(committedPaths, currentPreview, removedExistingEmptyFolder);
            TryDeleteStaging(stagingPath);
            return Failure((!rollbackResult.Attempted) ? PackageTransactionStatus.UserCancelled : (rollbackResult.Succeeded ? PackageTransactionStatus.RollbackSucceeded : PackageTransactionStatus.RollbackFailed), "Package creation was cancelled.", currentPreview, rollbackResult.Attempted, rollbackResult.Succeeded, fileSystem.DirectoryExists(stagingPath) ? stagingPath : null);
        }
        catch (Exception ex3) when (((ex3 is IOException || ex3 is UnauthorizedAccessException || ex3 is InvalidDataException || ex3 is JsonException || ex3 is JsonDocumentFormatException) ? 1 : 0) != 0)
        {
            RollbackResult rollbackResult2 = RollBack(committedPaths, currentPreview, removedExistingEmptyFolder);
            TryDeleteStaging(stagingPath);
            return Failure((!rollbackResult2.Attempted) ? PackageTransactionStatus.DestinationCommitFailure : (rollbackResult2.Succeeded ? PackageTransactionStatus.RollbackSucceeded : PackageTransactionStatus.RollbackFailed), "Package commit failed: " + ex3.Message, currentPreview, rollbackResult2.Attempted, rollbackResult2.Succeeded, fileSystem.DirectoryExists(stagingPath) ? stagingPath : null);
        }
        JsonFilesRegistrationResult registration = null;
        if (currentPreview.ProposedJsonFilesPath != null)
        {
            JsonFilesRegistrationPreview preview = await registrations.PreviewAsync(currentPreview.ProposedJsonFilesPath, Path.GetFileName(currentPreview.ProposedJsonPath), "Default", cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
            registration = await registrations.RegisterAsync(preview, cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
        }
        bool flag = false;
        string openWarning = null;
        if (request.OpenProjectAutomatically)
        {
            ProjectOperationResult projectOperationResult = await lifecycle.OpenAsync(currentPreview.ProposedJsonPath, request.DiscardCurrentProjectChangesWhenOpening, cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
            flag = projectOperationResult.Success;
            if (flag)
            {
                lifecycle.CurrentProject?.SetTemplateProvenance(template.DisplayName);
            }
            if (!flag)
            {
                openWarning = "The package is valid, but the project did not open: " + projectOperationResult.Message;
            }
        }
        List<string> list = currentPreview.Warnings.ToList();
        if (openWarning != null)
        {
            list.Add(openWarning);
        }
        if ((object)registration != null && !registration.Success)
        {
            list.Add("Package creation succeeded, but JsonFiles.json registration did not complete. Safe retry is available.");
            return new PackageCreationResult(PackageTransactionStatus.PackageCreatedRegistrationFailed, "The package was created and verified, but registration requires attention.", currentPreview, currentPreview.ProposedPackageRoot, currentPreview.ProposedJsonPath, currentPreview.ProposedModJsonPath, registration, flag, RollbackAttempted: false, RollbackSucceeded: false, null, list);
        }
        if (request.OpenProjectAutomatically && !flag)
        {
            return new PackageCreationResult(PackageTransactionStatus.PartialResultRequiresAttention, "The package was created and verified, but it could not become the active project.", currentPreview, currentPreview.ProposedPackageRoot, currentPreview.ProposedJsonPath, currentPreview.ProposedModJsonPath, registration, flag, RollbackAttempted: false, RollbackSucceeded: false, null, list);
        }
        return new PackageCreationResult(PackageTransactionStatus.CompleteSuccess, "The package was staged, verified, committed, and opened safely.", currentPreview, currentPreview.ProposedPackageRoot, currentPreview.ProposedJsonPath, currentPreview.ProposedModJsonPath, registration, flag, RollbackAttempted: false, RollbackSucceeded: false, null, list);
    }

    public async Task<JsonFilesRegistrationResult> RetryRegistrationAsync(PackageCreationResult partialResult, CancellationToken cancellationToken = default(CancellationToken))
    {
        ArgumentNullException.ThrowIfNull(partialResult, "partialResult");
        string proposedJsonFilesPath = partialResult.Preview.ProposedJsonFilesPath;
        string jsonPath = partialResult.JsonPath;
        if (!partialResult.PackageCreated || proposedJsonFilesPath == null || jsonPath == null)
        {
            return new JsonFilesRegistrationResult(JsonFilesRegistrationStatus.NotApplicable, "This transaction has no retryable Direct JsonFiles registration.", proposedJsonFilesPath ?? string.Empty, (jsonPath == null) ? string.Empty : Path.GetFileNameWithoutExtension(jsonPath), null, Changed: false, Array.Empty<string>());
        }
        JsonFilesRegistrationPreview preview = await registrations.PreviewAsync(proposedJsonFilesPath, Path.GetFileName(jsonPath), "Default", cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
        return await registrations.RegisterAsync(preview, cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
    }

    private async Task CommitDirectFilesAsync(PackageCreationRequest request, TemplateDocumentResult template, string stageJsonPath, string? stageManifestPath, PackageCreationPreview preview, List<string> committedPaths, CancellationToken cancellationToken)
    {
        if (fileSystem.FileExists(preview.ProposedJsonPath))
        {
            if (request.OverwritePolicy != PackageOverwritePolicy.ReplaceJsonOnly)
            {
                throw new IOException("The destination JSON exists and replacement was not approved.");
            }
            JsonWriteResult jsonWriteResult = await zeroSparkWriter.WriteAsync(new JsonWriteRequest(preview.ProposedJsonPath, template.Document, template.RequiredEntries, template.PlaceholderWarnings, template.RequiredEntries.Count == 0), cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
            if (!jsonWriteResult.Success)
            {
                throw new IOException(jsonWriteResult.ErrorDetails?.Message ?? "Direct JSON replacement failed.");
            }
        }
        else
        {
            fileSystem.MoveFile(stageJsonPath, preview.ProposedJsonPath);
            committedPaths.Add(preview.ProposedJsonPath);
        }
        if (stageManifestPath != null && preview.ProposedModJsonPath != null)
        {
            if (fileSystem.FileExists(preview.ProposedModJsonPath))
            {
                throw new IOException("The destination mod.json appeared after preview.");
            }
            fileSystem.MoveFile(stageManifestPath, preview.ProposedModJsonPath);
            committedPaths.Add(preview.ProposedModJsonPath);
        }
    }

    private void VerifyStagedLayout(string jsonPath, string? manifestPath, SparkForgeJsonDocument expected)
    {
        if (!fileSystem.FileExists(jsonPath))
        {
            throw new InvalidDataException("The staged ZeroSpark JSON is missing.");
        }
        SparkForgeJsonDocument sparkForgeJsonDocument = documentService.Load(fileSystem.ReadAllBytes(jsonPath));
        if (!JsonSemanticComparer.AreEquivalent(expected.Root, sparkForgeJsonDocument.Root))
        {
            throw new InvalidDataException("The staged ZeroSpark JSON is not semantically equivalent.");
        }
        VerifyManifest(manifestPath);
    }

    private void VerifyFinalLayout(PackageCreationPreview preview, SparkForgeJsonDocument expected)
    {
        if (!fileSystem.FileExists(preview.ProposedJsonPath))
        {
            throw new InvalidDataException("The final ZeroSpark JSON is missing.");
        }
        SparkForgeJsonDocument sparkForgeJsonDocument = documentService.Load(fileSystem.ReadAllBytes(preview.ProposedJsonPath));
        if (!JsonSemanticComparer.AreEquivalent(expected.Root, sparkForgeJsonDocument.Root))
        {
            throw new InvalidDataException("The final ZeroSpark JSON is not semantically equivalent.");
        }
        VerifyManifest(preview.ProposedModJsonPath);
    }

    private void VerifyManifest(string? manifestPath)
    {
        if (manifestPath != null)
        {
            if (!fileSystem.FileExists(manifestPath))
            {
                throw new InvalidDataException("The expected mod.json is missing.");
            }
            JsonNode manifest = JsonNode.Parse(fileSystem.ReadAllBytes(manifestPath));
            ModManifestValidationResult modManifestValidationResult = manifests.Validate(manifest);
            if (!modManifestValidationResult.IsValid)
            {
                throw new InvalidDataException("mod.json did not verify: " + string.Join(" ", modManifestValidationResult.Errors));
            }
        }
    }

    private RollbackResult RollBack(List<string> committedPaths, PackageCreationPreview preview, bool recreateEmptyPackageFolder)
    {
        if (committedPaths.Count == 0)
        {
            return new RollbackResult(Attempted: false, Succeeded: false);
        }
        try
        {
            foreach (string item in committedPaths.AsEnumerable().Reverse())
            {
                if (fileSystem.FileExists(item))
                {
                    fileSystem.DeleteFile(item);
                }
                else if (fileSystem.DirectoryExists(item))
                {
                    fileSystem.DeleteDirectory(item, recursive: true);
                }
            }
            if (recreateEmptyPackageFolder && preview.ProposedPackageRoot != null)
            {
                fileSystem.CreateDirectory(preview.ProposedPackageRoot);
            }
            return new RollbackResult(Attempted: true, Succeeded: true);
        }
        catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException) ? 1 : 0) != 0)
        {
            return new RollbackResult(Attempted: true, Succeeded: false);
        }
    }

    private void TryDeleteStaging(string stagingPath)
    {
        try
        {
            if (fileSystem.DirectoryExists(stagingPath))
            {
                fileSystem.DeleteDirectory(stagingPath, recursive: true);
            }
        }
        catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException) ? 1 : 0) != 0)
        {
        }
    }

    private static bool HasSameDestination(PackageCreationPreview confirmed, PackageCreationPreview current)
    {
        if (string.Equals(confirmed.CollisionToken, current.CollisionToken, StringComparison.Ordinal) && string.Equals(confirmed.ProposedPackageRoot, current.ProposedPackageRoot, StringComparison.OrdinalIgnoreCase) && string.Equals(confirmed.ProposedJsonPath, current.ProposedJsonPath, StringComparison.OrdinalIgnoreCase) && string.Equals(confirmed.ProposedModJsonPath, current.ProposedModJsonPath, StringComparison.OrdinalIgnoreCase))
        {
            return string.Equals(confirmed.ProposedJsonFilesPath, current.ProposedJsonFilesPath, StringComparison.OrdinalIgnoreCase);
        }
        return false;
    }

    private static PackageCreationResult Failure(PackageTransactionStatus status, string message, PackageCreationPreview preview, bool rollbackAttempted = false, bool rollbackSucceeded = false, string? recoverableStagingPath = null)
    {
        return new PackageCreationResult(status, message, preview, null, null, null, null, ProjectOpened: false, rollbackAttempted, rollbackSucceeded, recoverableStagingPath, preview.Warnings);
    }
}
