using System;
using System.CodeDom.Compiler;
using System.ComponentModel;
using System.Diagnostics;
using System.Windows;
using System.Windows.Markup;
using SparkForge.App.ViewModels;
using SparkForge.Core.Projects;
using SparkForge.Core.Settings;

namespace SparkForge.App;

public partial class MainWindow : Window, IComponentConnector
{
    private readonly ConvergenceWorkspaceViewModel viewModel;

    public event EventHandler? StartupCompleted;

    public MainWindow(ConvergenceWorkspaceViewModel viewModel)
    {
        this.viewModel = viewModel ?? throw new ArgumentNullException("viewModel");
        InitializeComponent();
        base.DataContext = viewModel;
        base.Loaded += WindowLoaded;
        base.Closing += WindowClosing;
    }

    private async void WindowLoaded(object sender, RoutedEventArgs e)
    {
        WindowPlacementSettings windowPlacement = viewModel.Project.WindowPlacement;
        Rect workArea = SystemParameters.WorkArea;
        double? width = windowPlacement.Width;
        if (width.HasValue)
        {
            double valueOrDefault = width.GetValueOrDefault();
            if (valueOrDefault >= 760.0 && valueOrDefault <= 5000.0)
            {
                base.Width = Math.Min(windowPlacement.Width.Value, workArea.Width);
            }
        }
        width = windowPlacement.Height;
        if (width.HasValue)
        {
            double valueOrDefault = width.GetValueOrDefault();
            if (valueOrDefault >= 520.0 && valueOrDefault <= 5000.0)
            {
                base.Height = Math.Min(windowPlacement.Height.Value, workArea.Height);
            }
        }
        width = windowPlacement.Left;
        if (width.HasValue)
        {
            double valueOrDefault2 = width.GetValueOrDefault();
            width = windowPlacement.Top;
            if (width.HasValue)
            {
                double valueOrDefault3 = width.GetValueOrDefault();
                if (valueOrDefault2 < workArea.Right - 80.0 && valueOrDefault3 < workArea.Bottom - 80.0 && valueOrDefault2 + base.Width > workArea.Left + 80.0 && valueOrDefault3 + base.Height > workArea.Top + 80.0)
                {
                    base.Left = Math.Max(workArea.Left, valueOrDefault2);
                    base.Top = Math.Max(workArea.Top, valueOrDefault3);
                }
            }
        }
        if (windowPlacement.IsMaximized)
        {
            base.WindowState = WindowState.Maximized;
        }
        await viewModel.InitializeAsync();
        StartupCompleted?.Invoke(this, EventArgs.Empty);
    }

    private void WindowClosing(object? sender, CancelEventArgs e)
    {
        Rect restoreBounds = base.RestoreBounds;
        viewModel.Project.CaptureWindowPlacement(restoreBounds.Left, restoreBounds.Top, restoreBounds.Width, restoreBounds.Height, base.WindowState == WindowState.Maximized);
    }

    private void DocumentTreeSelectedItemChanged(object sender, RoutedPropertyChangedEventArgs<object> e)
    {
        if (e.NewValue is ProjectJsonNode parameter && viewModel.Project.SelectNodeCommand.CanExecute(parameter))
        {
            viewModel.Project.SelectNodeCommand.Execute(parameter);
        }
    }

    private void ResourceTreeSelectedItemChanged(object sender, RoutedPropertyChangedEventArgs<object> e)
    {
        if (e.NewValue is ResourceArticle selectedResourceArticle)
        {
            viewModel.SelectedResourceArticle = selectedResourceArticle;
        }
    }

}
