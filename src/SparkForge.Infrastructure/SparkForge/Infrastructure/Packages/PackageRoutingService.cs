using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using SparkForge.Core.Packages;
using SparkForge.Core.Settings;

namespace SparkForge.Infrastructure.Packages;

public sealed class PackageRoutingService : IPackageRoutingService
{
    private sealed record RootValidation(OutputProfileValidationState State, IReadOnlyList<string> Warnings, IReadOnlyList<string> Missing, bool ReadOnly);

    private const int PathLengthWarningThreshold = 240;

    private readonly SparkForgeSettings settings;

    private readonly IPackageNamePolicy namePolicy;

    private readonly IPackageFileSystem fileSystem;

    public PackageRoutingService(SparkForgeSettings settings, IPackageNamePolicy namePolicy, IPackageFileSystem? fileSystem = null)
    {
        this.settings = settings ?? throw new ArgumentNullException("settings");
        this.namePolicy = namePolicy ?? throw new ArgumentNullException("namePolicy");
        this.fileSystem = fileSystem ?? new PhysicalPackageFileSystem();
    }

    public IReadOnlyList<PackageOutputProfile> CreateProfiles(SparkForgeSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings, "settings");
        return new global::_003C_003Ez__ReadOnlyArray<PackageOutputProfile>(new PackageOutputProfile[3]
        {
            CreateUnverumProfile(settings),
            CreateDirectProfile(settings),
            CreateCustomProfile(settings)
        });
    }

    public PackageCreationPreview BuildPreview(PackageCreationRequest request)
    {
        ArgumentNullException.ThrowIfNull(request, "request");
        PackageNameEvaluation packageNameEvaluation = namePolicy.Evaluate(request.PackageName, request.JsonFilenameOverride);
        List<string> list = new List<string>(packageNameEvaluation.Warnings);
        List<string> list2 = new List<string>(packageNameEvaluation.Errors);
        List<string> list3 = new List<string>();
        List<string> operations = new List<string>();
        List<string> list4 = new List<string>();
        PackageOutputProfile selectedOutputProfile = request.SelectedOutputProfile;
        bool flag = !string.IsNullOrWhiteSpace(request.DestinationOverride);
        if (request.RequestedOutputMode != selectedOutputProfile.Mode)
        {
            list2.Add("Requested output mode does not match the selected output profile.");
        }
        list.AddRange(selectedOutputProfile.Warnings);
        if (!flag)
        {
            list2.AddRange(selectedOutputProfile.MissingDependencies);
            if (selectedOutputProfile.ValidationState == OutputProfileValidationState.Invalid)
            {
                list2.Add("The selected output profile is invalid.");
            }
        }
        string text = request.DestinationOverride ?? selectedOutputProfile.RootPath;
        string text2 = null;
        try
        {
            if (!string.IsNullOrWhiteSpace(text))
            {
                text2 = fileSystem.GetFullPath(text);
            }
        }
        catch (Exception ex) when (((ex is ArgumentException || ex is NotSupportedException) ? 1 : 0) != 0)
        {
            list2.Add("Output root is invalid: " + ex.Message);
        }
        if (text2 == null)
        {
            list2.Add("An output root is required.");
            text2 = Path.GetFullPath(".");
        }
        bool flag2 = selectedOutputProfile.PackageFolderBehavior == PackageFolderBehavior.CreatePackageFolder;
        string text3 = (flag2 ? Path.Combine(text2, packageNameEvaluation.SanitizedPackageName) : null);
        string text4 = Path.Combine(selectedOutputProfile.JsonDestinationBehavior switch
        {
            JsonDestinationBehavior.PackageRoot => text3 ?? text2,
            JsonDestinationBehavior.ContentSubfolder => Path.Combine(text3 ?? text2, selectedOutputProfile.ContentFolderName ?? "Json"),
            _ => text2,
        }, packageNameEvaluation.JsonFileName);
        string text5 = (selectedOutputProfile.ModJsonExpected ? Path.Combine(text3 ?? text2, "mod.json") : null);
        string text6 = ((request.RegisterWithJsonFiles && selectedOutputProfile.JsonFilesRegistrationApplicable) ? (selectedOutputProfile.JsonFilesPath ?? Path.Combine(text2, "JsonFiles.json")) : null);
        string text7 = ((text6 == null) ? null : Path.GetFileNameWithoutExtension(packageNameEvaluation.JsonFileName));
        PackageCollisionState packageCollisionState = (packageNameEvaluation.IsValid ? InspectCollisions(request, text2, text3, text4, text5, list3, list2, list) : PackageCollisionState.None);
        if (request.RegisterWithJsonFiles && !selectedOutputProfile.JsonFilesRegistrationApplicable)
        {
            list2.Add("JsonFiles.json registration is only applicable to Direct ZeroSpark output.");
        }
        if (text6 != null && !fileSystem.FileExists(text6))
        {
            list2.Add("The selected JsonFiles.json does not exist.");
        }
        if (text4.Length >= 240 || (text5?.Length ?? 0) >= 240)
        {
            list.Add("The proposed layout approaches the Windows path-length compatibility limit.");
        }
        DestinationSafety destinationSafety = (IsInside(settings.GameRoot, text4) ? DestinationSafety.LiveGameTree : ((!flag && selectedOutputProfile.IsInsideLiveGameTree) ? DestinationSafety.LiveGameTree : ((!IsUnderAnyConfiguredRoot(text4)) ? DestinationSafety.Unknown : DestinationSafety.Isolated)));
        switch (destinationSafety)
        {
            case DestinationSafety.LiveGameTree:
                list.Add("The proposed destination is inside the configured live game tree.");
                break;
            case DestinationSafety.Unknown:
                list.Add("The destination is not under a configured source root; review it carefully.");
                break;
        }
        BuildTreeAndOperations(selectedOutputProfile, packageNameEvaluation, text3, text4, text5, text6, text7, list4, operations);
        bool approvedPackageJsonUpdate = request.OverwritePolicy == PackageOverwritePolicy.ReplaceJsonOnly &&
                                         fileSystem.FileExists(text4) &&
                                         ((flag2 && text3 != null && fileSystem.DirectoryExists(text3)) ||
                                          (!flag2 && packageCollisionState == PackageCollisionState.ExistingJson));
        bool flag3 = packageCollisionState == PackageCollisionState.None ||
                     (packageCollisionState == PackageCollisionState.ExistingEmptyPackageFolder && request.AllowExistingEmptyPackageFolder) ||
                     approvedPackageJsonUpdate;
        if (approvedPackageJsonUpdate)
        {
            list.Add("The exact destination JSON already exists. Only that JSON will be replaced; existing mod.json and other package files will be preserved.");
            operations.Clear();
            operations.Add("Replace and verify existing ZeroSpark JSON: " + text4);
            operations.Add("Preserve existing package manifest and all other package files.");
        }
        if (!flag3 && packageCollisionState != PackageCollisionState.None)
        {
            list2.Add(fileSystem.FileExists(text4)
                ? "The exact destination JSON already exists. Confirm its replacement from the export screen, or choose a different package/JSON name."
                : "The proposed destination has a collision that must be resolved before creation.");
        }
        string templateName = GetTemplateName(request.StarterSource ?? PackageStarterSource.Empty);
        return new PackageCreationPreview(request, packageNameEvaluation.SanitizedPackageName, text3, text4, text5, text6, text7, null, list4, operations, list3.Distinct<string>(StringComparer.OrdinalIgnoreCase).ToArray(), packageCollisionState, list.Distinct<string>(StringComparer.Ordinal).ToArray(), list2.Distinct<string>(StringComparer.Ordinal).ToArray(), destinationSafety, new MirrorClassificationResult(MirrorClassification.Unrelated, "No counterpart has been evaluated yet."), templateName, Array.Empty<string>(), CreateCollisionToken(text3, text4, text5), RequiresFinalConfirmation: true, packageNameEvaluation.IsValid && list2.Count == 0 && flag3);
    }

    public IReadOnlyList<string> FindMirrorCandidates(PackageCreationPreview preview)
    {
        ArgumentNullException.ThrowIfNull(preview, "preview");
        string fileName = Path.GetFileName(preview.ProposedJsonPath);
        object source = preview.Request.RequestedOutputMode switch
        {
            PackageOutputMode.Unverum => new string[1] { settings.ZeroSparkJsonFolder },
            PackageOutputMode.DirectZeroSpark => new string[1] { settings.UnverumModsRoot },
            _ => new string[2] { settings.ZeroSparkJsonFolder, settings.UnverumModsRoot },
        };
        List<string> list = new List<string>();
        foreach (string item in ((IEnumerable<string>)source).Where((string path) => !string.IsNullOrWhiteSpace(path)))
        {
            try
            {
                string fullPath = fileSystem.GetFullPath(item);
                if (fileSystem.DirectoryExists(fullPath))
                {
                    list.AddRange(fileSystem.EnumerateFiles(fullPath, fileName, recursive: true));
                }
            }
            catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException || ex is ArgumentException) ? 1 : 0) != 0)
            {
            }
        }
        return list.Where((string path) => !string.Equals(fileSystem.GetFullPath(path), fileSystem.GetFullPath(preview.ProposedJsonPath), StringComparison.OrdinalIgnoreCase)).Distinct<string>(StringComparer.OrdinalIgnoreCase).ToArray();
    }

    private UnverumOutputProfile CreateUnverumProfile(SparkForgeSettings sourceSettings)
    {
        RootValidation rootValidation = ValidateConfiguredRoot(sourceSettings.UnverumModsRoot);
        return new UnverumOutputProfile(sourceSettings.UnverumModsRoot, IsInside(sourceSettings.GameRoot, sourceSettings.UnverumModsRoot), rootValidation.State, rootValidation.Warnings, rootValidation.Missing, PackageLayoutConvention.UnverumJsonOnlyRoot, rootValidation.ReadOnly);
    }

    private DirectZeroSparkOutputProfile CreateDirectProfile(SparkForgeSettings sourceSettings)
    {
        RootValidation rootValidation = ValidateConfiguredRoot(sourceSettings.ZeroSparkJsonFolder);
        string text = sourceSettings.JsonFilesPath;
        if (string.IsNullOrWhiteSpace(text) && !string.IsNullOrWhiteSpace(sourceSettings.ZeroSparkJsonFolder))
        {
            text = Path.Combine(sourceSettings.ZeroSparkJsonFolder, "JsonFiles.json");
        }
        return new DirectZeroSparkOutputProfile(sourceSettings.ZeroSparkJsonFolder, text, IsInside(sourceSettings.GameRoot, sourceSettings.ZeroSparkJsonFolder), rootValidation.State, rootValidation.Warnings, rootValidation.Missing, rootValidation.ReadOnly);
    }

    private CustomOutputProfile CreateCustomProfile(SparkForgeSettings sourceSettings)
    {
        string text = sourceSettings.LastSaveFolder ?? ((sourceSettings.CustomScanRoots.Count > 0) ? sourceSettings.CustomScanRoots[0] : null);
        RootValidation rootValidation = ValidateConfiguredRoot(text, allowMissingConfiguration: true);
        return new CustomOutputProfile(text, CreatePackageFolder: true, IncludeModManifest: false, IsInside(sourceSettings.GameRoot, text), rootValidation.State, rootValidation.Warnings, rootValidation.Missing, rootValidation.ReadOnly);
    }

    private RootValidation ValidateConfiguredRoot(string? root, bool allowMissingConfiguration = false)
    {
        if (string.IsNullOrWhiteSpace(root))
        {
            if (!allowMissingConfiguration)
            {
                return new RootValidation(OutputProfileValidationState.Invalid, Array.Empty<string>(), new global::_003C_003Ez__ReadOnlySingleElementList<string>("The output root is not configured."), ReadOnly: false);
            }
            return new RootValidation(OutputProfileValidationState.Warning, new global::_003C_003Ez__ReadOnlySingleElementList<string>("Choose a custom output root before previewing."), Array.Empty<string>(), ReadOnly: false);
        }
        try
        {
            string fullPath = fileSystem.GetFullPath(root);
            if (!fileSystem.DirectoryExists(fullPath))
            {
                return new RootValidation(OutputProfileValidationState.Invalid, Array.Empty<string>(), new global::_003C_003Ez__ReadOnlySingleElementList<string>("Configured output root does not exist: " + fullPath), ReadOnly: false);
            }
            fileSystem.EnumerateFileSystemEntries(fullPath);
            bool flag = (fileSystem.GetAttributes(fullPath) & FileAttributes.ReadOnly) != 0;
            int state = (flag ? 1 : 0);
            IReadOnlyList<string> warnings;
            if (!flag)
            {
                IReadOnlyList<string> readOnlyList = Array.Empty<string>();
                warnings = readOnlyList;
            }
            else
            {
                IReadOnlyList<string> readOnlyList = new global::_003C_003Ez__ReadOnlySingleElementList<string>("The configured output root is marked read-only.");
                warnings = readOnlyList;
            }
            return new RootValidation((OutputProfileValidationState)state, warnings, Array.Empty<string>(), flag);
        }
        catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException || ex is ArgumentException || ex is NotSupportedException) ? 1 : 0) != 0)
        {
            return new RootValidation(OutputProfileValidationState.Invalid, Array.Empty<string>(), new global::_003C_003Ez__ReadOnlySingleElementList<string>("Configured output root is inaccessible: " + ex.Message), ReadOnly: true);
        }
    }

    private PackageCollisionState InspectCollisions(PackageCreationRequest request, string root, string? packageRoot, string jsonPath, string? modJsonPath, List<string> existing, List<string> errors, List<string> warnings)
    {
        try
        {
            if (!fileSystem.DirectoryExists(root))
            {
                errors.Add("The selected output root does not exist.");
                return PackageCollisionState.Inaccessible;
            }
            fileSystem.EnumerateFileSystemEntries(root);
            string expectedName = ((packageRoot == null) ? Path.GetFileName(jsonPath) : Path.GetFileName(packageRoot));
            string text = fileSystem.EnumerateFileSystemEntries(root).FirstOrDefault((string path) => string.Equals(Path.GetFileName(path), expectedName, StringComparison.OrdinalIgnoreCase) && !string.Equals(Path.GetFileName(path), expectedName, StringComparison.Ordinal));
            if (text != null)
            {
                existing.Add(text);
                return PackageCollisionState.CaseInsensitiveCollision;
            }
            if (packageRoot != null && fileSystem.FileExists(packageRoot))
            {
                existing.Add(packageRoot);
                return PackageCollisionState.ExistingNonEmptyPackageFolder;
            }
            if (packageRoot != null && fileSystem.DirectoryExists(packageRoot))
            {
                existing.Add(packageRoot);
                IReadOnlyList<string> readOnlyList = fileSystem.EnumerateFileSystemEntries(packageRoot);
                if (readOnlyList.Count == 0)
                {
                    warnings.Add("The package folder already exists but is empty.");
                    return PackageCollisionState.ExistingEmptyPackageFolder;
                }
                existing.AddRange(readOnlyList);
                if (modJsonPath != null && fileSystem.FileExists(modJsonPath))
                {
                    return PackageCollisionState.ExistingManifest;
                }
                return PackageCollisionState.ExistingNonEmptyPackageFolder;
            }
            if (fileSystem.FileExists(jsonPath))
            {
                existing.Add(jsonPath);
                return PackageCollisionState.ExistingJson;
            }
            if (modJsonPath != null && fileSystem.FileExists(modJsonPath))
            {
                existing.Add(modJsonPath);
                return PackageCollisionState.ExistingManifest;
            }
            if (fileSystem.DirectoryExists(jsonPath))
            {
                existing.Add(jsonPath);
                return PackageCollisionState.ExistingJson;
            }
            return PackageCollisionState.None;
        }
        catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException || ex is ArgumentException) ? 1 : 0) != 0)
        {
            errors.Add("The destination could not be inspected: " + ex.Message);
            return PackageCollisionState.Inaccessible;
        }
    }

    private static void BuildTreeAndOperations(PackageOutputProfile profile, PackageNameEvaluation name, string? packageRoot, string jsonPath, string? modJsonPath, string? jsonFilesPath, string? registrationName, List<string> tree, List<string> operations)
    {
        if (packageRoot != null)
        {
            tree.Add(Path.GetFileName(packageRoot) + "\\");
            if (modJsonPath != null)
            {
                tree.Add("  mod.json");
            }
            string relativePath = Path.GetRelativePath(packageRoot, jsonPath);
            tree.Add("  " + relativePath);
            operations.Add("Create package folder: " + packageRoot);
        }
        else
        {
            tree.Add(name.JsonFileName);
            if (modJsonPath != null)
            {
                tree.Add("mod.json");
            }
        }
        operations.Add("Create verified ZeroSpark JSON: " + jsonPath);
        if (modJsonPath != null)
        {
            operations.Add("Create neutral audited manifest: " + modJsonPath);
        }
        if (jsonFilesPath != null)
        {
            operations.Add("Register '" + registrationName + "' in Default: " + jsonFilesPath);
        }
        if (profile.MirroringApplicable)
        {
            operations.Add("Inspect counterpart roots without synchronizing them.");
        }
    }

    private string CreateCollisionToken(string? packageRoot, string jsonPath, string? modJsonPath)
    {
        StringBuilder stringBuilder = new StringBuilder();
        foreach (string item in new string[3] { packageRoot, jsonPath, modJsonPath }.Where((string path) => !string.IsNullOrWhiteSpace(path)))
        {
            stringBuilder.Append(item).Append('|');
            if (fileSystem.FileExists(item))
            {
                stringBuilder.Append("file:").Append(fileSystem.GetAttributes(item)).Append(':')
                    .Append(new FileInfo(item).Length);
            }
            else if (fileSystem.DirectoryExists(item))
            {
                IOrderedEnumerable<string> values = fileSystem.EnumerateFileSystemEntries(item).Select(Path.GetFileName).Order<string>(StringComparer.OrdinalIgnoreCase);
                stringBuilder.Append("dir:").AppendJoin(',', values);
            }
            else
            {
                stringBuilder.Append("missing");
            }
            stringBuilder.AppendLine();
        }
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(stringBuilder.ToString())));
    }

    private bool IsUnderAnyConfiguredRoot(string path)
    {
        return (from root in new string[3] { settings.UnverumModsRoot, settings.ZeroSparkJsonFolder, settings.LastSaveFolder }.Concat(settings.CustomScanRoots)
                where !string.IsNullOrWhiteSpace(root)
                select root).Any((string root) => IsInside(root, path));
    }

    private static bool IsInside(string? root, string? path)
    {
        if (string.IsNullOrWhiteSpace(root) || string.IsNullOrWhiteSpace(path))
        {
            return false;
        }
        try
        {
            string text = Path.GetFullPath(root).TrimEnd(new char[2]
            {
                Path.DirectorySeparatorChar,
                Path.AltDirectorySeparatorChar
            }) + Path.DirectorySeparatorChar;
            string fullPath = Path.GetFullPath(path);
            return fullPath.StartsWith(text, StringComparison.OrdinalIgnoreCase) || string.Equals(fullPath.TrimEnd(Path.DirectorySeparatorChar), text.TrimEnd(Path.DirectorySeparatorChar), StringComparison.OrdinalIgnoreCase);
        }
        catch (Exception ex) when (((ex is ArgumentException || ex is NotSupportedException) ? 1 : 0) != 0)
        {
            return false;
        }
    }

    private static string GetTemplateName(PackageStarterSource source)
    {
        return source.Kind switch
        {
            PackageStarterKind.EmptyZeroSparkDocument => "Empty ZeroSpark JSON",
            PackageStarterKind.CopiedExistingDocument => "Copied existing document",
            PackageStarterKind.BuiltInTemplate => source.TemplateId?.ToString() ?? "Built-in template",
            _ => "Unknown starter",
        };
    }
}
