using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using SparkForge.Core.Contracts;

namespace SparkForge.App.Controls;

public sealed class TransformationGraphCanvas : FrameworkElement
{
    private const double NodeWidth = 210.0;

    private const double NodeHeight = 112.0;

    private const double ConnectorRadius = 8.0;

    private TransformationGraphNode? draggingNode;

    private bool dragHistoryCaptured;

    private TransformationGraphNode? connectingNode;

    private Point dragOffset;

    private Point connectionPoint;

    private Point panStart;

    private Vector panOrigin;

    private bool panning;

    private double zoom = 1.0;

    private Vector pan = new Vector(20.0, 20.0);

    public static readonly DependencyProperty NodesProperty = DependencyProperty.Register("Nodes", typeof(IEnumerable), typeof(TransformationGraphCanvas), new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty EdgesProperty = DependencyProperty.Register("Edges", typeof(IEnumerable), typeof(TransformationGraphCanvas), new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty SelectedNodeProperty = DependencyProperty.Register("SelectedNode", typeof(TransformationGraphNode), typeof(TransformationGraphCanvas), new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty SelectedEdgeProperty = DependencyProperty.Register("SelectedEdge", typeof(TransformationGraphEdge), typeof(TransformationGraphCanvas), new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

    public IEnumerable? Nodes
    {
        get
        {
            return (IEnumerable)GetValue(NodesProperty);
        }
        set
        {
            SetValue(NodesProperty, value);
        }
    }

    public IEnumerable? Edges
    {
        get
        {
            return (IEnumerable)GetValue(EdgesProperty);
        }
        set
        {
            SetValue(EdgesProperty, value);
        }
    }

    public TransformationGraphNode? SelectedNode
    {
        get
        {
            return (TransformationGraphNode)GetValue(SelectedNodeProperty);
        }
        set
        {
            SetValue(SelectedNodeProperty, value);
        }
    }

    public TransformationGraphEdge? SelectedEdge
    {
        get
        {
            return (TransformationGraphEdge)GetValue(SelectedEdgeProperty);
        }
        set
        {
            SetValue(SelectedEdgeProperty, value);
        }
    }

    public event EventHandler<GraphConnectionRequestedEventArgs>? ConnectionRequested;

    public event EventHandler<GraphNodeSelectedEventArgs>? NodeSelected;

    public event EventHandler<GraphEdgeSelectedEventArgs>? EdgeSelected;

    public event EventHandler<GraphNodeSelectedEventArgs>? NodeMoveStarted;

    public TransformationGraphCanvas()
    {
        base.Focusable = true;
        base.ClipToBounds = true;
        base.Cursor = Cursors.Arrow;
        base.MouseLeftButtonDown += LeftDown;
        base.MouseLeftButtonUp += LeftUp;
        base.MouseMove += MovePointer;
        AddHandler(Mouse.PreviewMouseWheelEvent, new MouseWheelEventHandler(Wheel), handledEventsToo: true);
        base.MouseDown += MiddleDown;
        base.MouseUp += MiddleUp;
        base.SizeChanged += delegate
        {
            InvalidateVisual();
        };
    }

    public void FitGraph()
    {
        TransformationGraphNode[] array = GraphNodes().ToArray();
        if (array.Length == 0 || base.ActualWidth <= 0.0 || base.ActualHeight <= 0.0)
        {
            zoom = 1.0;
            pan = new Vector(20.0, 20.0);
            InvalidateVisual();
            return;
        }
        double num = array.Min((TransformationGraphNode item) => item.X);
        double num2 = array.Min((TransformationGraphNode item) => item.Y);
        double num3 = array.Max((TransformationGraphNode item) => item.X + 210.0);
        double num4 = array.Max((TransformationGraphNode item) => item.Y + 112.0 + (double)(Math.Max(0, GraphEdges().Count((TransformationGraphEdge edge) => edge.IsRevert && edge.SourceNodeId.Equals(item.Id, StringComparison.OrdinalIgnoreCase))) * 30));
        zoom = Math.Clamp(Math.Min((base.ActualWidth - 50.0) / Math.Max(1.0, num3 - num), (base.ActualHeight - 50.0) / Math.Max(1.0, num4 - num2)), 0.25, 1.5);
        pan = new Vector(25.0 - num * zoom, 25.0 - num2 * zoom);
        InvalidateVisual();
    }

    protected override void OnRender(DrawingContext drawingContext)
    {
        base.OnRender(drawingContext);
        drawingContext.DrawRectangle(new SolidColorBrush(Color.FromRgb(31, 36, 51)), null, new Rect(base.RenderSize));
        DrawGrid(drawingContext);
        drawingContext.PushTransform(new TranslateTransform(pan.X, pan.Y));
        drawingContext.PushTransform(new ScaleTransform(zoom, zoom));
        Dictionary<string, TransformationGraphNode> dictionary = GraphNodes().ToDictionary<TransformationGraphNode, string>((TransformationGraphNode item) => item.Id, StringComparer.OrdinalIgnoreCase);
        Dictionary<string, int> dictionary2 = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        foreach (TransformationGraphEdge item in GraphEdges())
        {
            if (dictionary.TryGetValue(item.SourceNodeId, out var value) && dictionary.TryGetValue(item.ResultNodeId, out var value2))
            {
                if (item.IsRevert)
                {
                    int valueOrDefault = dictionary2.GetValueOrDefault(value.Id);
                    dictionary2[value.Id] = valueOrDefault + 1;
                    DrawRevertFootnote(drawingContext, item, value, value2, valueOrDefault);
                }
                else
                {
                    DrawEdge(drawingContext, item, value, value2);
                }
            }
        }
        if (connectingNode != null)
        {
            Point start = new Point(connectingNode.X + 210.0, connectingNode.Y + 56.0);
            DrawCurve(drawingContext, start, ToGraph(connectionPoint), new Pen(Brushes.Gold, 2.0));
        }
        foreach (TransformationGraphNode value3 in dictionary.Values)
        {
            DrawNode(drawingContext, value3);
        }
        drawingContext.Pop();
        drawingContext.Pop();
    }

    protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
    {
        base.OnPropertyChanged(e);
        if (e.Property == FrameworkElement.TagProperty)
        {
            InvalidateVisual();
        }
    }

    private void DrawGrid(DrawingContext drawingContext)
    {
        Pen pen = new Pen(new SolidColorBrush(Color.FromArgb(35, byte.MaxValue, byte.MaxValue, byte.MaxValue)), 1.0);
        double num = 32.0 * zoom;
        if (!(num < 10.0))
        {
            for (double num2 = pan.X % num; num2 < base.ActualWidth; num2 += num)
            {
                drawingContext.DrawLine(pen, new Point(num2, 0.0), new Point(num2, base.ActualHeight));
            }
            for (double num3 = pan.Y % num; num3 < base.ActualHeight; num3 += num)
            {
                drawingContext.DrawLine(pen, new Point(0.0, num3), new Point(base.ActualWidth, num3));
            }
        }
    }

    private void DrawNode(DrawingContext context, TransformationGraphNode node)
    {
        bool flag = node == SelectedNode;
        context.DrawRoundedRectangle(rectangle: new Rect(node.X, node.Y, 210.0, 112.0), brush: flag ? new SolidColorBrush(Color.FromRgb(65, 78, 126)) : new SolidColorBrush(Color.FromRgb(48, 55, 78)), pen: new Pen(flag ? Brushes.Gold : new SolidColorBrush(Color.FromRgb(111, 126, 178)), flag ? 3.0 : 1.5), radiusX: 8.0, radiusY: 8.0);
        FormattedText formattedText = new FormattedText(node.Character.Name, CultureInfo.CurrentUICulture, FlowDirection.LeftToRight, new Typeface("Segoe UI Semibold"), 15.0, Brushes.White, VisualTreeHelper.GetDpi(this).PixelsPerDip)
        {
            MaxTextWidth = 182.0,
            MaxTextHeight = 40.0,
            Trimming = TextTrimming.CharacterEllipsis
        };
        context.DrawText(formattedText, new Point(node.X + 14.0, node.Y + 12.0));
        FormattedText formattedText2 = new FormattedText(string.IsNullOrWhiteSpace(node.Character.Form) ? "Base / unspecified form" : node.Character.Form, CultureInfo.CurrentUICulture, FlowDirection.LeftToRight, new Typeface("Segoe UI"), 11.0, new SolidColorBrush(Color.FromRgb(178, 190, 226)), VisualTreeHelper.GetDpi(this).PixelsPerDip)
        {
            MaxTextWidth = 182.0,
            Trimming = TextTrimming.CharacterEllipsis
        };
        context.DrawText(formattedText2, new Point(node.X + 14.0, node.Y + 58.0));
        FormattedText formattedText3 = new FormattedText(node.Id, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, new Typeface("Consolas"), 12.0, new SolidColorBrush(Color.FromRgb(202, 210, 238)), VisualTreeHelper.GetDpi(this).PixelsPerDip);
        context.DrawText(formattedText3, new Point(node.X + 14.0, node.Y + 83.0));
        context.DrawEllipse(new SolidColorBrush(Color.FromRgb(123, 150, byte.MaxValue)), new Pen(Brushes.White, 1.0), new Point(node.X, node.Y + 56.0), 8.0, 8.0);
        context.DrawEllipse(new SolidColorBrush(Color.FromRgb(byte.MaxValue, 170, 61)), new Pen(Brushes.White, 1.0), new Point(node.X + 210.0, node.Y + 56.0), 8.0, 8.0);
    }

    private void DrawEdge(DrawingContext context, TransformationGraphEdge edge, TransformationGraphNode source, TransformationGraphNode result)
    {
        SlotRecommendationResult? slotRecommendation = edge.SlotRecommendation;
        SolidColorBrush solidColorBrush = (((object)slotRecommendation != null && slotRecommendation.RequestedIsOccupied) ? new SolidColorBrush(Color.FromRgb(byte.MaxValue, 119, 92)) : ((edge.MappingStatus == GraphMappingStatus.MappedWithWarnings) ? Brushes.Gold : new SolidColorBrush(Color.FromRgb(107, 211, 174))));
        Pen pen = new Pen(solidColorBrush, (edge == SelectedEdge) ? 4.0 : 2.5);
        Point start = new Point(source.X + 210.0, source.Y + 56.0);
        Point end = new Point(result.X, result.Y + 56.0);
        DrawCurve(context, start, end, pen);
        DrawEdgeLabel(context, edge, start, end, solidColorBrush);
    }

    private void DrawRevertFootnote(DrawingContext context, TransformationGraphEdge edge, TransformationGraphNode source, TransformationGraphNode result, int row)
    {
        bool flag = edge == SelectedEdge;
        SolidColorBrush brush = (flag ? Brushes.Gold : new SolidColorBrush(Color.FromRgb(142, 167, 235)));
        Rect rectangle = RevertFootnoteRect(source, row);
        context.DrawRoundedRectangle(new SolidColorBrush(Color.FromRgb(38, 45, 65)), new Pen(brush, flag ? 2.5 : 1.25), rectangle, 5.0, 5.0);
        FormattedText formattedText = new FormattedText($"↩ Revert to {result.Character.Name} · P{edge.Panel}/S{edge.Slot} · Cost {edge.BlastStockCost.GetValueOrDefault()}", CultureInfo.CurrentUICulture, FlowDirection.LeftToRight, new Typeface("Segoe UI Semibold"), 10.5, Brushes.White, VisualTreeHelper.GetDpi(this).PixelsPerDip)
        {
            MaxTextWidth = rectangle.Width - 12.0,
            Trimming = TextTrimming.CharacterEllipsis
        };
        context.DrawText(formattedText, new Point(rectangle.X + 6.0, rectangle.Y + 5.0));
    }

    private static Rect RevertFootnoteRect(TransformationGraphNode source, int row)
    {
        return new Rect(source.X, source.Y + 112.0 + 7.0 + (double)(row * 30), 210.0, 25.0);
    }

    private void DrawEdgeLabel(DrawingContext context, TransformationGraphEdge edge, Point start, Point end, Brush accent)
    {
        string text = $"Panel {edge.Panel} · Slot {edge.Slot} · {AnimationLabel(edge.AnimationSelection)}";
        if (edge.BlastStockCost.HasValue || edge.HpRecovery.HasValue)
        {
            text = text + "\nCost " + (edge.BlastStockCost?.ToString(CultureInfo.InvariantCulture) ?? "—") + " · HP " + (edge.HpRecovery?.ToString("0", CultureInfo.InvariantCulture) ?? "—");
        }
        FormattedText formattedText = new FormattedText(text, CultureInfo.CurrentUICulture, FlowDirection.LeftToRight, new Typeface("Segoe UI Semibold"), 10.5, Brushes.White, VisualTreeHelper.GetDpi(this).PixelsPerDip);
        double num = (start.X + end.X) / 2.0 - formattedText.Width / 2.0;
        double num2 = (start.Y + end.Y) / 2.0 - formattedText.Height / 2.0;
        context.DrawRoundedRectangle(rectangle: new Rect(num - 6.0, num2 - 4.0, formattedText.Width + 12.0, formattedText.Height + 8.0), brush: new SolidColorBrush(Color.FromArgb(230, 27, 32, 47)), pen: new Pen(accent, 1.0), radiusX: 5.0, radiusY: 5.0);
        context.DrawText(formattedText, new Point(num, num2));
    }

    private static string AnimationLabel(int value)
    {
        return value switch
        {
            0 => "Powering Up 1",
            1 => "Powering Up 2",
            2 => "Powering Up 3",
            3 => "Powering Down",
            4 => "Fusion",
            5 => "Potara",
            6 => "Powering Up 2 Alt",
            7 => "Powering Up 3 Alt",
            _ => $"Animation {value}",
        };
    }

    private static void DrawCurve(DrawingContext context, Point start, Point end, Pen pen)
    {
        double num = Math.Max(70.0, Math.Abs(end.X - start.X) * 0.45);
        StreamGeometry streamGeometry = new StreamGeometry();
        using (StreamGeometryContext streamGeometryContext = streamGeometry.Open())
        {
            streamGeometryContext.BeginFigure(start, isFilled: false, isClosed: false);
            streamGeometryContext.BezierTo(new Point(start.X + num, start.Y), new Point(end.X - num, end.Y), end, isStroked: true, isSmoothJoin: false);
        }
        streamGeometry.Freeze();
        context.DrawGeometry(null, pen, streamGeometry);
    }

    private void LeftDown(object sender, MouseButtonEventArgs e)
    {
        Focus();
        CaptureMouse();
        Point position = e.GetPosition(this);
        Point point = ToGraph(position);
        TransformationGraphNode transformationGraphNode = HitNode(point);
        if (transformationGraphNode != null)
        {
            SelectedNode = transformationGraphNode;
            this.NodeSelected?.Invoke(this, new GraphNodeSelectedEventArgs(transformationGraphNode));
            if (Math.Abs(point.X - (transformationGraphNode.X + 210.0)) <= 18.0)
            {
                connectingNode = transformationGraphNode;
                connectionPoint = position;
            }
            else
            {
                draggingNode = transformationGraphNode;
                dragHistoryCaptured = false;
                dragOffset = new Point(point.X - transformationGraphNode.X, point.Y - transformationGraphNode.Y);
            }
            InvalidateVisual();
        }
        else
        {
            TransformationGraphEdge transformationGraphEdge = HitEdge(point);
            if (transformationGraphEdge != null)
            {
                SelectedEdge = transformationGraphEdge;
                this.EdgeSelected?.Invoke(this, new GraphEdgeSelectedEventArgs(transformationGraphEdge));
                InvalidateVisual();
            }
            else
            {
                panning = true;
                panStart = position;
                panOrigin = pan;
                base.Cursor = Cursors.Hand;
            }
        }
    }

    private void LeftUp(object sender, MouseButtonEventArgs e)
    {
        if (connectingNode != null)
        {
            TransformationGraphNode transformationGraphNode = HitNode(ToGraph(e.GetPosition(this)));
            if (transformationGraphNode != null && transformationGraphNode != connectingNode)
            {
                this.ConnectionRequested?.Invoke(this, new GraphConnectionRequestedEventArgs(connectingNode, transformationGraphNode));
            }
        }
        connectingNode = null;
        draggingNode = null;
        panning = false;
        ReleaseMouseCapture();
        base.Cursor = Cursors.Arrow;
        InvalidateVisual();
    }

    private void MovePointer(object sender, MouseEventArgs e)
    {
        Point position = e.GetPosition(this);
        if (draggingNode != null && e.LeftButton == MouseButtonState.Pressed)
        {
            if (!dragHistoryCaptured)
            {
                this.NodeMoveStarted?.Invoke(this, new GraphNodeSelectedEventArgs(draggingNode));
                dragHistoryCaptured = true;
            }
            Point point = ToGraph(position);
            draggingNode.X = point.X - dragOffset.X;
            draggingNode.Y = point.Y - dragOffset.Y;
            InvalidateVisual();
        }
        else if (connectingNode != null && e.LeftButton == MouseButtonState.Pressed)
        {
            connectionPoint = position;
            InvalidateVisual();
        }
        else if (panning && (e.MiddleButton == MouseButtonState.Pressed || e.LeftButton == MouseButtonState.Pressed))
        {
            Vector vector = position - panStart;
            pan = panOrigin + vector;
            InvalidateVisual();
        }
    }

    private void Wheel(object sender, MouseWheelEventArgs e)
    {
        Point position = e.GetPosition(this);
        Point point = ToGraph(position);
        zoom = Math.Clamp(zoom * ((e.Delta > 0) ? 1.12 : 0.89), 0.2, 2.5);
        pan = new Vector(position.X - point.X * zoom, position.Y - point.Y * zoom);
        InvalidateVisual();
        e.Handled = true;
    }

    private void MiddleDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ChangedButton == MouseButton.Middle)
        {
            panning = true;
            panStart = e.GetPosition(this);
            panOrigin = pan;
            CaptureMouse();
            base.Cursor = Cursors.Hand;
        }
    }

    private void MiddleUp(object sender, MouseButtonEventArgs e)
    {
        if (e.ChangedButton == MouseButton.Middle)
        {
            panning = false;
            ReleaseMouseCapture();
            base.Cursor = Cursors.Arrow;
        }
    }

    private Point ToGraph(Point screen)
    {
        return new Point((screen.X - pan.X) / zoom, (screen.Y - pan.Y) / zoom);
    }

    private TransformationGraphNode? HitNode(Point point)
    {
        return GraphNodes().LastOrDefault((TransformationGraphNode node) => new Rect(node.X - 12.0, node.Y, 234.0, 112.0).Contains(point));
    }

    private TransformationGraphEdge? HitEdge(Point point)
    {
        Dictionary<string, TransformationGraphNode> nodes = GraphNodes().ToDictionary<TransformationGraphNode, string>((TransformationGraphNode item) => item.Id, StringComparer.OrdinalIgnoreCase);
        Dictionary<string, int> dictionary = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        foreach (TransformationGraphEdge item in from item in GraphEdges()
                                                 where item.IsRevert
                                                 select item)
        {
            if (nodes.TryGetValue(item.SourceNodeId, out var value))
            {
                int valueOrDefault = dictionary.GetValueOrDefault(value.Id);
                dictionary[value.Id] = valueOrDefault + 1;
                if (RevertFootnoteRect(value, valueOrDefault).Contains(point))
                {
                    return item;
                }
            }
        }
        return GraphEdges().FirstOrDefault((TransformationGraphEdge edge) => !edge.IsRevert && nodes.TryGetValue(edge.SourceNodeId, out var value2) && nodes.TryGetValue(edge.ResultNodeId, out var value3) && DistanceToSegment(point, new Point(value2.X + 210.0, value2.Y + 56.0), new Point(value3.X, value3.Y + 56.0)) < 12.0);
    }

    private static double DistanceToSegment(Point point, Point start, Point end)
    {
        double lengthSquared = (end - start).LengthSquared;
        if (lengthSquared == 0.0)
        {
            return (point - start).Length;
        }
        double num = Math.Clamp(Vector.Multiply(point - start, end - start) / lengthSquared, 0.0, 1.0);
        return (point - (start + num * (end - start))).Length;
    }

    private IEnumerable<TransformationGraphNode> GraphNodes()
    {
        return Nodes?.Cast<TransformationGraphNode>() ?? Array.Empty<TransformationGraphNode>();
    }

    private IEnumerable<TransformationGraphEdge> GraphEdges()
    {
        return Edges?.Cast<TransformationGraphEdge>() ?? Array.Empty<TransformationGraphEdge>();
    }
}
