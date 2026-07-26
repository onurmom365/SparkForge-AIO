namespace SparkForge.Core.Projects;

public enum DocumentPersistenceState
{
    Clean,
    Dirty,
    SaveInProgress,
    SavedVerified,
    SaveFailed,
    SaveConflict
}
