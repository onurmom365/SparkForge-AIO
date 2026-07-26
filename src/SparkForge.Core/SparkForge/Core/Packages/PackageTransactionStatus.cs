namespace SparkForge.Core.Packages;

public enum PackageTransactionStatus
{
    CompleteSuccess,
    PackageCreatedRegistrationFailed,
    PreviewInvalid,
    Collision,
    UserCancelled,
    StagingFailure,
    ManifestValidationFailure,
    JsonValidationFailure,
    DestinationCommitFailure,
    RollbackSucceeded,
    RollbackFailed,
    PartialResultRequiresAttention
}
