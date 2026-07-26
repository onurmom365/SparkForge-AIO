using SparkForge.Core.Projects;

namespace SparkForge.App.Services;

public interface IProjectDialogService
{
    string? PickOpenJson(string? initialDirectory);

    string? PickSaveJson(string? initialDirectory, string? suggestedFileName);

    string? PickFolder(string? initialDirectory, string title);

    bool ConfirmDiscardChanges(string action);

    bool ConfirmOverwrite(string path);

    bool ConfirmLiveGameWrite(string path);

    bool ConfirmRestoreOverCurrent(string backupPath, string currentPath);

    ExternalChangeChoice ResolveExternalChange(ExternalChangeResult change);

    void ShowInformation(string title, string message);

    void ShowError(string title, string message);

    void OpenContainingFolder(string path);
}
