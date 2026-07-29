using System;
using System.IO;
using System.Windows;
using System.Windows.Threading;
using SparkForge.App.Services;
using SparkForge.App.ViewModels;
using SparkForge.Core.Json;
using SparkForge.Core.Packages;
using SparkForge.Core.Projects;
using SparkForge.Core.Settings;
using SparkForge.Infrastructure.Builders;
using SparkForge.Infrastructure.Characters;
using SparkForge.Infrastructure.Diagnostics;
using SparkForge.Infrastructure.Packages;
using SparkForge.Infrastructure.Persistence;
using SparkForge.Infrastructure.Projects;
using SparkForge.Infrastructure.Settings;
using SparkForge.Infrastructure.Tooling;

namespace SparkForge.App;

public sealed partial class App : Application, IDisposable
{
    private JsonSettingsStore? settingsStore;

    private ProjectWorkspaceViewModel? workspace;

    private ConvergenceWorkspaceViewModel? convergenceWorkspace;

    private AppLogService? logService;

    private bool startupSmokeMode;

    private bool disposed;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        try
        {
            string baseDirectory = AppContext.BaseDirectory;
            startupSmokeMode = e.Args.Contains<string>("--startup-smoke", StringComparer.OrdinalIgnoreCase);
            bool portableMode = e.Args.Contains<string>("--portable", StringComparer.OrdinalIgnoreCase) || File.Exists(Path.Combine(baseDirectory, "SparkForge.portable"));
            SettingsLocation settingsLocation = SettingsLocationResolver.Resolve(baseDirectory, portableMode);
            settingsStore = new JsonSettingsStore(settingsLocation);
            SparkForgeSettings result = settingsStore.LoadAsync().GetAwaiter().GetResult();
            AppThemeService.Apply(result.Theme);
            logService = new AppLogService(settingsLocation.LogDirectory);
            base.DispatcherUnhandledException += HandleDispatcherException;
            JsonDocumentService jsonDocumentService = new JsonDocumentService();
            PhysicalJsonFileOperations fileOperations = new PhysicalJsonFileOperations();
            JsonWritePipeline jsonWritePipeline = new JsonWritePipeline(jsonDocumentService, fileOperations);
            AtomicJsonFileWriter atomicJsonFileWriter = new AtomicJsonFileWriter(fileOperations);
            ProjectDocumentInspector inspector = new ProjectDocumentInspector(jsonDocumentService);
            ProjectClassificationService classificationService = new ProjectClassificationService(result);
            ExternalChangeDetector externalChangeDetector = new ExternalChangeDetector();
            RecoveryService recoveryService = new RecoveryService(jsonDocumentService, jsonWritePipeline, inspector);
            ProjectLifecycleService lifecycle = new ProjectLifecycleService(jsonDocumentService, jsonWritePipeline, inspector, classificationService, externalChangeDetector, recoveryService);
            WindowsProjectDialogService dialogs = new WindowsProjectDialogService();
            PhysicalPackageFileSystem fileSystem = new PhysicalPackageFileSystem();
            PackageRoutingService packageRoutingService = new PackageRoutingService(result, new PackageNamePolicy(), fileSystem);
            BuiltInTemplateCatalog builtInTemplateCatalog = new BuiltInTemplateCatalog(jsonDocumentService);
            ModManifestService manifests = new ModManifestService();
            JsonFilesRegistrationService registrations = new JsonFilesRegistrationService(atomicJsonFileWriter);
            MirrorClassificationService mirrorClassificationService = new MirrorClassificationService(jsonDocumentService, fileSystem);
            IPackageCreationService packageCreationService = new PackageCreationService(packageRoutingService, builtInTemplateCatalog, manifests, jsonWritePipeline, atomicJsonFileWriter, registrations, mirrorClassificationService, jsonDocumentService, lifecycle, fileSystem);
            workspace = new ProjectWorkspaceViewModel(lifecycle, settingsStore, dialogs, result, packageCreationService, packageRoutingService, builtInTemplateCatalog, new WindowsCreatePackageDialogService());
            CharacterCatalogService catalogService = new CharacterCatalogService(jsonDocumentService, null, atomicJsonFileWriter);
            CharacterPortraitService portraitService = new CharacterPortraitService();
            string userLibraryPath = (string.IsNullOrWhiteSpace(result.DonorLibraryPath) ? Path.Combine(settingsLocation.RootDirectory, "donors.json") : result.DonorLibraryPath);
            DonorLibraryService donorService = new DonorLibraryService(atomicJsonFileWriter, userLibraryPath);
            SchemaActionBuilderService schemaActionBuilderService = new SchemaActionBuilderService(jsonDocumentService);
            SlotRecommendationService slotRecommendationService = new SlotRecommendationService();
            QuickBuildViewModel quickBuildViewModel = new QuickBuildViewModel(workspace, catalogService, portraitService, donorService, schemaActionBuilderService, new QuickBuildExportService(jsonDocumentService, jsonWritePipeline, schemaActionBuilderService, packageRoutingService, packageCreationService, registrations), slotRecommendationService, new TransformationGraphService(jsonDocumentService), new WindowsPathDiscoveryService(), jsonDocumentService, new WindowsCharacterPickerService(catalogService, portraitService), dialogs);
            convergenceWorkspace = new ConvergenceWorkspaceViewModel(workspace, catalogService, portraitService, donorService, schemaActionBuilderService, new JsonReferenceIndexService(jsonDocumentService), new ProjectDiagnosticsService(), new ConflictRepairService(jsonDocumentService, atomicJsonFileWriter, slotRecommendationService), new DependencyDiscoveryService(), new DpEditorService(atomicJsonFileWriter), new IconManagerService(), new UploadPreparationService(), new MirrorSyncService(jsonDocumentService, jsonWritePipeline, mirrorClassificationService), builtInTemplateCatalog, new TemplateLibraryService(builtInTemplateCatalog, jsonDocumentService, atomicJsonFileWriter, Path.Combine(settingsLocation.WorkspaceDirectory, "Templates")), new ProjectSnapshotService(), new DocumentMaintenanceService(jsonDocumentService), jsonDocumentService, atomicJsonFileWriter, Path.Combine(settingsLocation.WorkspaceDirectory, "Snapshots"), inspector, logService, quickBuildViewModel);
            quickBuildViewModel.AdvancedPreviewProvider = convergenceWorkspace.PreviewAdvancedForExport;
            MainWindow mainWindow = (MainWindow)(base.MainWindow = new MainWindow(convergenceWorkspace));
            if (startupSmokeMode)
            {
                mainWindow.StartupCompleted += delegate
                {
                    Shutdown(0);
                };
            }
            mainWindow.Show();
        }
        catch (Exception ex)
        {
            if (startupSmokeMode)
            {
                try
                {
                    logService?.WriteAsync("Fatal", "Startup smoke failed", ex.ToString(), ex).GetAwaiter().GetResult();
                }
                catch
                {
                }
                Shutdown(1);
                return;
            }
            MessageBox.Show("SparkForge could not start safely.\n\n" + ex.Message, "SparkForge startup failed", MessageBoxButton.OK, MessageBoxImage.Hand);
            Shutdown(1);
        }
    }

    protected override void OnExit(ExitEventArgs e)
    {
        try
        {
            if (!startupSmokeMode)
            {
                workspace?.PersistSettingsAsync().GetAwaiter().GetResult();
            }
        }
        catch
        {
        }
        finally
        {
            Dispose();
        }
        base.OnExit(e);
    }

    public void Dispose()
    {
        if (!disposed)
        {
            settingsStore?.Dispose();
            convergenceWorkspace?.Dispose();
            logService?.Dispose();
            disposed = true;
            GC.SuppressFinalize(this);
        }
    }

    private void HandleDispatcherException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        if (startupSmokeMode)
        {
            e.Handled = true;
            Shutdown(2);
            return;
        }
        try
        {
            logService?.WriteAsync("Fatal", "Unhandled UI exception", e.Exception.Message, e.Exception).GetAwaiter().GetResult();
        }
        catch
        {
        }
        MessageBox.Show("SparkForge encountered an unexpected error and stopped the current operation.\n\n" + e.Exception.Message + "\n\nYour source files were not intentionally changed. Review the project save state and recovery backups before continuing.", "SparkForge error", MessageBoxButton.OK, MessageBoxImage.Hand);
        e.Handled = true;
    }
}
