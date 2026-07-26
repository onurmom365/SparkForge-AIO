using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;
using SparkForge.Core.Packages;
using SparkForge.Core.Persistence;

namespace SparkForge.Infrastructure.Packages;

public sealed class JsonFilesRegistrationService : IJsonFilesRegistrationService
{
    private static readonly string[] KnownSections = new string[2] { "Default", "Unverum" };

    private static readonly JsonSerializerOptions SerializerOptions = new JsonSerializerOptions
    {
        WriteIndented = true
    };

    private readonly IAtomicJsonFileWriter writer;

    public JsonFilesRegistrationService(IAtomicJsonFileWriter writer)
    {
        this.writer = writer ?? throw new ArgumentNullException("writer");
    }

    public async Task<JsonFilesRegistrationPreview> PreviewAsync(string jsonFilesPath, string jsonFileName, string section = "Default", CancellationToken cancellationToken = default(CancellationToken))
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(jsonFilesPath, "jsonFilesPath");
        ArgumentException.ThrowIfNullOrWhiteSpace(jsonFileName, "jsonFileName");
        string fullPath = Path.GetFullPath(jsonFilesPath);
        string registrationName = Path.GetFileNameWithoutExtension(jsonFileName);
        List<string> warnings = new List<string>();
        List<string> errors = new List<string>();
        if ((!(section == "Default") && !(section == "Unverum")) || 1 == 0)
        {
            errors.Add("Only the audited Default and Unverum sections are supported.");
            return InvalidPreview(fullPath, section, registrationName, errors);
        }
        byte[] array;
        try
        {
            array = await File.ReadAllBytesAsync(fullPath, cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
        }
        catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException) ? 1 : 0) != 0)
        {
            errors.Add("JsonFiles.json could not be read: " + ex.Message);
            return InvalidPreview(fullPath, section, registrationName, errors);
        }
        JsonObject root;
        try
        {
            root = (JsonNode.Parse(array) as JsonObject) ?? throw new JsonException("Root must be an object.");
        }
        catch (JsonException ex2)
        {
            errors.Add("JsonFiles.json is malformed: " + ex2.Message);
            return InvalidPreview(fullPath, section, registrationName, errors, Convert.ToHexString(SHA256.HashData(array)));
        }
        if (!(root[section] is JsonArray))
        {
            errors.Add("The audited '" + section + "' array is missing or is not an array.");
            return BuildPreview(root, array, fullPath, section, registrationName, alreadyRegistered: false, warnings, errors);
        }
        string[] knownSections = KnownSections;
        foreach (string text in knownSections)
        {
            if (root[text] is JsonArray source && source.Any((JsonNode item) => !(item is JsonValue jsonValue) || !jsonValue.TryGetValue<string>(out string _)))
            {
                errors.Add("Section '" + text + "' contains a non-string entry and was not changed.");
            }
        }
        bool flag = (from value in KnownSections.Select((string name) => root[name]).OfType<JsonArray>().SelectMany((JsonArray result) => result)
                .OfType<JsonValue>()
                     select (!value.TryGetValue<string>(out string value2)) ? null : value2).Any((string value) => string.Equals(value, registrationName, StringComparison.OrdinalIgnoreCase));
        JsonObject jsonObject = (JsonObject)root.DeepClone();
        if (!flag && errors.Count == 0)
        {
            ((JsonArray)jsonObject[section]).Add(registrationName);
        }
        else if (flag)
        {
            warnings.Add("The registration already exists; no duplicate will be added.");
        }
        return new JsonFilesRegistrationPreview(fullPath, section, registrationName, Convert.ToHexString(SHA256.HashData(array)), errors.Count == 0, flag, root.ToJsonString(SerializerOptions), jsonObject.ToJsonString(SerializerOptions), warnings, errors);
    }

    public async Task<JsonFilesRegistrationResult> RegisterAsync(JsonFilesRegistrationPreview preview, CancellationToken cancellationToken = default(CancellationToken))
    {
        ArgumentNullException.ThrowIfNull(preview, "preview");
        if (!preview.IsValid)
        {
            return Failure(JsonFilesRegistrationStatus.InvalidDocument, "Registration preview is invalid.", preview);
        }
        if (preview.AlreadyRegistered)
        {
            return new JsonFilesRegistrationResult(JsonFilesRegistrationStatus.AlreadyRegistered, "The bare JSON filename is already registered; no write was needed.", preview.JsonFilesPath, preview.RegistrationName, null, Changed: false, preview.Warnings);
        }
        byte[] source;
        try
        {
            source = await File.ReadAllBytesAsync(preview.JsonFilesPath, cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
        }
        catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException) ? 1 : 0) != 0)
        {
            return Failure(JsonFilesRegistrationStatus.WriteFailed, "JsonFiles.json could not be reopened: " + ex.Message, preview);
        }
        if (!string.Equals(Convert.ToHexString(SHA256.HashData(source)), preview.SourceSha256, StringComparison.Ordinal))
        {
            return Failure(JsonFilesRegistrationStatus.WriteFailed, "JsonFiles.json changed after preview; create a new preview before retrying.", preview);
        }
        JsonNode document;
        try
        {
            document = JsonNode.Parse(preview.AfterJson) ?? throw new JsonException("The previewed document is null.");
        }
        catch (JsonException ex2)
        {
            return Failure(JsonFilesRegistrationStatus.InvalidDocument, "The previewed registration is invalid: " + ex2.Message, preview);
        }
        AtomicJsonWriteResult write = await writer.WriteAsync(new AtomicJsonWriteRequest(preview.JsonFilesPath, document, CreateBackup: true), cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
        if (!write.Success)
        {
            return new JsonFilesRegistrationResult(JsonFilesRegistrationStatus.WriteFailed, write.ErrorMessage ?? "JsonFiles.json registration failed.", preview.JsonFilesPath, preview.RegistrationName, write.BackupPath, Changed: false, preview.Warnings);
        }
        try
        {
            JsonObject verified = JsonNode.Parse(await File.ReadAllBytesAsync(preview.JsonFilesPath, cancellationToken).ConfigureAwait(continueOnCapturedContext: false)) as JsonObject;
            if (KnownSections.Select((string name) => verified?[name]).OfType<JsonArray>().SelectMany((JsonArray array) => array)
                .OfType<JsonValue>()
                .Count((JsonValue value) => value.TryGetValue<string>(out string value2) && string.Equals(value2, preview.RegistrationName, StringComparison.OrdinalIgnoreCase)) != 1)
            {
                return new JsonFilesRegistrationResult(JsonFilesRegistrationStatus.VerificationFailed, "The registration write completed but did not verify exactly once.", preview.JsonFilesPath, preview.RegistrationName, write.BackupPath, Changed: true, preview.Warnings);
            }
        }
        catch (Exception ex3) when (((ex3 is IOException || ex3 is JsonException) ? 1 : 0) != 0)
        {
            return new JsonFilesRegistrationResult(JsonFilesRegistrationStatus.VerificationFailed, "The registration could not be reopened for verification: " + ex3.Message, preview.JsonFilesPath, preview.RegistrationName, write.BackupPath, Changed: true, preview.Warnings);
        }
        return new JsonFilesRegistrationResult(JsonFilesRegistrationStatus.Registered, "JsonFiles.json was backed up, atomically updated, and verified.", preview.JsonFilesPath, preview.RegistrationName, write.BackupPath, Changed: true, preview.Warnings);
    }

    private static JsonFilesRegistrationPreview BuildPreview(JsonObject root, byte[] bytes, string path, string section, string registrationName, bool alreadyRegistered, List<string> warnings, List<string> errors)
    {
        return new JsonFilesRegistrationPreview(path, section, registrationName, Convert.ToHexString(SHA256.HashData(bytes)), errors.Count == 0, alreadyRegistered, root.ToJsonString(SerializerOptions), root.ToJsonString(SerializerOptions), warnings, errors);
    }

    private static JsonFilesRegistrationPreview InvalidPreview(string path, string section, string registrationName, List<string> errors, string sourceSha256 = "")
    {
        return new JsonFilesRegistrationPreview(path, section, registrationName, sourceSha256, IsValid: false, AlreadyRegistered: false, string.Empty, string.Empty, Array.Empty<string>(), errors);
    }

    private static JsonFilesRegistrationResult Failure(JsonFilesRegistrationStatus status, string message, JsonFilesRegistrationPreview preview)
    {
        return new JsonFilesRegistrationResult(status, message, preview.JsonFilesPath, preview.RegistrationName, null, Changed: false, preview.Warnings);
    }
}
