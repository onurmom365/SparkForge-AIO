using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;
using SparkForge.Core.Json;
using SparkForge.Core.Packages;

namespace SparkForge.Infrastructure.Packages;

public sealed class MirrorClassificationService : IMirrorClassificationService
{
    private readonly IJsonDocumentService documentService;

    private readonly IPackageFileSystem fileSystem;

    public MirrorClassificationService(IJsonDocumentService documentService, IPackageFileSystem? fileSystem = null)
    {
        this.documentService = documentService ?? throw new ArgumentNullException("documentService");
        this.fileSystem = fileSystem ?? new PhysicalPackageFileSystem();
    }

    public Task<MirrorClassificationResult> ClassifyAsync(string proposedFileName, ReadOnlyMemory<byte> proposedContent, IReadOnlyList<string> candidatePaths, CancellationToken cancellationToken = default(CancellationToken))
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(proposedFileName, "proposedFileName");
        ArgumentNullException.ThrowIfNull(candidatePaths, "candidatePaths");
        string a = Convert.ToHexString(SHA256.HashData(proposedContent.Span));
        SparkForgeJsonDocument sparkForgeJsonDocument = null;
        bool flag = false;
        bool flag2 = false;
        foreach (string candidatePath in candidatePaths)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (!string.Equals(Path.GetFileName(candidatePath), Path.GetFileName(proposedFileName), StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }
            flag2 = true;
            try
            {
                byte[] array = fileSystem.ReadAllBytes(candidatePath);
                string b = Convert.ToHexString(SHA256.HashData(array));
                if (string.Equals(a, b, StringComparison.Ordinal))
                {
                    return Task.FromResult(new MirrorClassificationResult(MirrorClassification.ExactMirror, "An exact byte-for-byte counterpart exists.", candidatePath));
                }
                if (sparkForgeJsonDocument == null)
                {
                    sparkForgeJsonDocument = documentService.Load(proposedContent.Span);
                }
                SparkForgeJsonDocument sparkForgeJsonDocument2 = documentService.Load(array);
                if (JsonSemanticComparer.AreEquivalent(sparkForgeJsonDocument.Root, sparkForgeJsonDocument2.Root))
                {
                    return Task.FromResult(new MirrorClassificationResult(MirrorClassification.LikelyMirror, "A same-name counterpart has semantically equivalent JSON.", candidatePath));
                }
                if (HaveSameActionSignatures(sparkForgeJsonDocument, sparkForgeJsonDocument2))
                {
                    return Task.FromResult(new MirrorClassificationResult(MirrorClassification.LikelyMirror, "A same-name counterpart has matching group/action signatures but different values.", candidatePath));
                }
            }
            catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException || ex is JsonDocumentFormatException) ? 1 : 0) != 0)
            {
                flag = true;
            }
        }
        if (flag2 && !flag)
        {
            return Task.FromResult(new MirrorClassificationResult(MirrorClassification.SameNameDifferentContents, "A same-name counterpart exists with different contents."));
        }
        if (flag)
        {
            return Task.FromResult(new MirrorClassificationResult(MirrorClassification.Unknown, "A possible counterpart could not be read safely."));
        }
        return Task.FromResult(new MirrorClassificationResult(MirrorClassification.Unrelated, "No same-name counterpart was found."));
    }

    private static bool HaveSameActionSignatures(SparkForgeJsonDocument left, SparkForgeJsonDocument right)
    {
        HashSet<string> signatures = GetSignatures(left);
        HashSet<string> signatures2 = GetSignatures(right);
        if (signatures.Count > 0)
        {
            return signatures.SetEquals(signatures2);
        }
        return false;
    }

    private static HashSet<string> GetSignatures(SparkForgeJsonDocument document)
    {
        HashSet<string> hashSet = new HashSet<string>(StringComparer.Ordinal);
        foreach (KeyValuePair<string, JsonNode> item in document.Root)
        {
            if (item.Key == "ZeroSparkVersion" || !(item.Value is JsonObject jsonObject))
            {
                continue;
            }
            foreach (KeyValuePair<string, JsonNode> item2 in jsonObject)
            {
                hashSet.Add(item.Key + "\u001f" + item2.Key);
            }
        }
        return hashSet;
    }
}
