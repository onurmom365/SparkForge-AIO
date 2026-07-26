using System;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Windows;
using Microsoft.Win32;
using SparkForge.Core.Projects;

namespace SparkForge.App.Services;

public sealed class WindowsProjectDialogService : IProjectDialogService
{
    public string? PickOpenJson(string? initialDirectory)
    {
        OpenFileDialog openFileDialog = new OpenFileDialog
        {
            Title = "Open ZeroSpark JSON copy",
            Filter = "JSON files (*.json)|*.json|All files (*.*)|*.*",
            CheckFileExists = true,
            Multiselect = false,
            InitialDirectory = (Directory.Exists(initialDirectory) ? initialDirectory : null)
        };
        if (openFileDialog.ShowDialog() != true)
        {
            return null;
        }
        return openFileDialog.FileName;
    }

    public string? PickSaveJson(string? initialDirectory, string? suggestedFileName)
    {
        SaveFileDialog saveFileDialog = new SaveFileDialog
        {
            Title = "Save verified ZeroSpark JSON as",
            Filter = "JSON files (*.json)|*.json|All files (*.*)|*.*",
            AddExtension = true,
            DefaultExt = ".json",
            OverwritePrompt = false,
            FileName = suggestedFileName,
            InitialDirectory = (Directory.Exists(initialDirectory) ? initialDirectory : null)
        };
        if (saveFileDialog.ShowDialog() != true)
        {
            return null;
        }
        return saveFileDialog.FileName;
    }

    public string? PickFolder(string? initialDirectory, string title)
    {
        OpenFolderDialog openFolderDialog = new OpenFolderDialog
        {
            Title = title,
            InitialDirectory = (Directory.Exists(initialDirectory) ? initialDirectory : null),
            Multiselect = false
        };
        if (openFolderDialog.ShowDialog() != true)
        {
            return null;
        }
        return openFolderDialog.FolderName;
    }

    public bool ConfirmDiscardChanges(string action)
    {
        return MessageBox.Show(action + " will discard unapplied editor text or unsaved in-memory changes. Continue?", "Discard changes?", MessageBoxButton.YesNo, MessageBoxImage.Exclamation, MessageBoxResult.No) == MessageBoxResult.Yes;
    }

    public bool ConfirmOverwrite(string path)
    {
        return MessageBox.Show("The destination already exists:\n\n" + path + "\n\nReplace it through the verified backup pipeline?", "Confirm overwrite", MessageBoxButton.YesNo, MessageBoxImage.Exclamation, MessageBoxResult.No) == MessageBoxResult.Yes;
    }

    public bool ConfirmLiveGameWrite(string path)
    {
        return MessageBox.Show("This destination is inside the configured live game tree:\n\n" + path + "\n\nWriting there is intentionally blocked unless you explicitly continue.", "Live game destination", MessageBoxButton.YesNo, MessageBoxImage.Exclamation, MessageBoxResult.No) == MessageBoxResult.Yes;
    }

    public bool ConfirmRestoreOverCurrent(string backupPath, string currentPath)
    {
        return MessageBox.Show($"Recovery source:\n{backupPath}\n\nActive file to replace:\n{currentPath}\n\nSparkForge will create another safety backup first. Continue?", "Replace active file from recovery?", MessageBoxButton.YesNo, MessageBoxImage.Exclamation, MessageBoxResult.No) == MessageBoxResult.Yes;
    }

    public ExternalChangeChoice ResolveExternalChange(ExternalChangeResult change)
    {
        ExternalChangeDialog externalChangeDialog = new ExternalChangeDialog(change);
        externalChangeDialog.Owner = Application.Current?.MainWindow;
        externalChangeDialog.ShowDialog();
        return externalChangeDialog.Choice;
    }

    public void ShowInformation(string title, string message)
    {
        MessageBox.Show(message, title, MessageBoxButton.OK, MessageBoxImage.Asterisk);
    }

    public void ShowError(string title, string message)
    {
        MessageBox.Show(message, title, MessageBoxButton.OK, MessageBoxImage.Hand);
    }

    public void OpenContainingFolder(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path, "path");
        string text = (Directory.Exists(path) ? path : Path.GetDirectoryName(Path.GetFullPath(path)));
        if (text == null || !Directory.Exists(text))
        {
            ShowError("Folder unavailable", "The containing folder no longer exists.");
            return;
        }
        try
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = "explorer.exe",
                Arguments = "\"" + text + "\"",
                UseShellExecute = true
            });
        }
        catch (Exception ex) when (((ex is InvalidOperationException || ex is Win32Exception) ? 1 : 0) != 0)
        {
            ShowError("Folder unavailable", ex.Message);
        }
    }
}
