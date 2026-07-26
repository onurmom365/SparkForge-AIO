using System;
using System.CodeDom.Compiler;
using System.Diagnostics;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Markup;
using SparkForge.App.Controls;
using SparkForge.App.ViewModels;
using SparkForge.Core.Contracts;

namespace SparkForge.App.Views;

public partial class QuickBuildWorkspace : UserControl, IComponentConnector
{
    public QuickBuildWorkspace()
    {
        InitializeComponent();
    }

    private void FitGraphClick(object sender, RoutedEventArgs e)
    {
        GraphCanvas.FitGraph();
    }

    private void OpenExportClick(object sender, RoutedEventArgs e)
    {
        if (base.DataContext is QuickBuildViewModel viewModel)
        {
            QuickBuildExportDialog quickBuildExportDialog = new QuickBuildExportDialog(viewModel);
            quickBuildExportDialog.Owner = Window.GetWindow(this);
            quickBuildExportDialog.ShowDialog();
        }
    }

    private void GraphConnectionRequested(object? sender, GraphConnectionRequestedEventArgs e)
    {
        if (base.DataContext is QuickBuildViewModel quickBuildViewModel)
        {
            quickBuildViewModel.Graph.ConnectNodes(e.Source, e.Result);
            GraphCanvas.InvalidateVisual();
        }
    }

    private void GraphNodeSelected(object? sender, GraphNodeSelectedEventArgs e)
    {
        if (base.DataContext is QuickBuildViewModel quickBuildViewModel)
        {
            quickBuildViewModel.Graph.SelectedNode = e.Node;
            quickBuildViewModel.Graph.SelectedEdge = null;
        }
    }

    private void GraphEdgeSelected(object? sender, GraphEdgeSelectedEventArgs e)
    {
        if (base.DataContext is QuickBuildViewModel quickBuildViewModel)
        {
            quickBuildViewModel.Graph.SelectRoute(e.Edge);
            quickBuildViewModel.RefreshSelectedGraphRouteGuidance();
        }
    }

    private void GraphNodeMoveStarted(object? sender, GraphNodeSelectedEventArgs e)
    {
        if (base.DataContext is QuickBuildViewModel quickBuildViewModel)
        {
            quickBuildViewModel.Graph.CaptureUndoState("moved character");
        }
    }

    private void GraphEdgeEditBeginning(object sender, EventArgs e)
    {
        if (base.DataContext is QuickBuildViewModel quickBuildViewModel)
        {
            TransformationGraphWorkspaceViewModel graph = quickBuildViewModel.Graph;
            if (graph != null && graph.SelectedEdge != null)
            {
                quickBuildViewModel.Graph.CaptureUndoState("route settings");
            }
        }
    }

    private void GraphEdgeFieldChanged(object sender, SelectionChangedEventArgs e)
    {
        if (base.DataContext is QuickBuildViewModel quickBuildViewModel && sender is ComboBox comboBox && (comboBox.IsDropDownOpen || comboBox.IsKeyboardFocusWithin))
        {
            quickBuildViewModel.Graph.NotifySelectedEdgeChanged();
            quickBuildViewModel.RefreshSelectedGraphRouteGuidance();
        }
        GraphCanvas.InvalidateVisual();
    }

    private void GraphEdgeBooleanChanged(object sender, RoutedEventArgs e)
    {
        if (base.DataContext is QuickBuildViewModel quickBuildViewModel)
        {
            quickBuildViewModel.Graph.NotifySelectedEdgeChanged();
            quickBuildViewModel.RefreshSelectedGraphRouteGuidance();
        }
        GraphCanvas.InvalidateVisual();
    }

    private void GraphEdgeTextChanged(object sender, RoutedEventArgs e)
    {
        if (sender is TextBox target)
        {
            BindingExpression bindingExpression = BindingOperations.GetBindingExpression(target, TextBox.TextProperty);
            bindingExpression?.UpdateSource();
            if (bindingExpression != null && bindingExpression.ParentBinding.Path?.Path.EndsWith(".Slot", StringComparison.Ordinal) == true && base.DataContext is QuickBuildViewModel quickBuildViewModel)
            {
                TransformationGraphWorkspaceViewModel graph = quickBuildViewModel.Graph;
                if (graph != null && graph.SelectedEdge != null)
                {
                    quickBuildViewModel.Graph.SelectedEdge.ExperimentalSlotConfirmed = false;
                }
            }
        }
        if (base.DataContext is QuickBuildViewModel quickBuildViewModel2)
        {
            quickBuildViewModel2.Graph.NotifySelectedEdgeChanged();
            quickBuildViewModel2.RefreshSelectedGraphRouteGuidance();
        }
        GraphCanvas.InvalidateVisual();
    }

    private void RouteEditorPreviewMouseWheel(object sender, MouseWheelEventArgs e)
    {
        if (sender is not ScrollViewer viewer)
        {
            return;
        }

        viewer.ScrollToVerticalOffset(viewer.VerticalOffset - e.Delta);
        e.Handled = true;
    }

}
