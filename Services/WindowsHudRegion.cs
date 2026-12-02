using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Threading;
using Avalonia.VisualTree;

namespace EndfieldCharge.Services;

/// <summary>
/// Restricts the native window to the animated HUD silhouettes. Avalonia hit testing alone
/// cannot pass clicks through the HWND to windows belonging to other processes.
/// </summary>
internal sealed class WindowsHudRegion
{
    private readonly Window _window;
    private readonly Func<IEnumerable<(Visual Visual, double Radius)>> _shapes;
    private readonly DispatcherTimer _timer;
    private List<RegionShape>? _previous;
    private IntPtr _previousHandle;

    public WindowsHudRegion(Window window, Func<IEnumerable<(Visual Visual, double Radius)>> shapes)
    {
        _window = window;
        _shapes = shapes;
        _timer = new DispatcherTimer(DispatcherPriority.Render)
        {
            Interval = TimeSpan.FromMilliseconds(16),
        };
        _timer.Tick += (_, _) => Update();
        window.PropertyChanged += (_, e) =>
        {
            if (e.Property != Visual.IsVisibleProperty) return;
            if (window.IsVisible && OperatingSystem.IsWindows())
            {
                Update();
                _timer.Start();
            }
            else
            {
                _timer.Stop();
                _previous = null;
            }
        };
        window.Closed += (_, _) => _timer.Stop();
    }

    public void Update()
    {
        if (!OperatingSystem.IsWindows()) return;
        var hwnd = _window.TryGetPlatformHandle()?.Handle ?? IntPtr.Zero;
        if (hwnd == IntPtr.Zero) return;

        var shapes = new List<RegionShape>();
        foreach (var (visual, radius) in _shapes())
        {
            // Include parent opacity (e.g. hidden adapter stacks), but not Window.IsVisible:
            // ShowPositioned also calls this before Show to avoid a rectangular first frame.
            bool visible = true;
            for (Visual? parent = visual; parent != null && parent != _window;
                 parent = parent.GetVisualParent())
            {
                if (!parent.IsVisible || parent.Opacity <= 0)
                {
                    visible = false;
                    break;
                }
            }
            if (!visible || visual.Bounds.Width <= 0 || visual.Bounds.Height <= 0) continue;
            var transform = visual.TransformToVisual(_window);
            if (transform is not { } matrix) continue;
            var bounds = new Rect(visual.Bounds.Size).TransformToAABB(matrix);
            if (bounds.Width <= 0 || bounds.Height <= 0) continue;

            double dpi = _window.RenderScaling;
            double rx = Math.Min(radius, visual.Bounds.Width / 2) * bounds.Width / visual.Bounds.Width;
            double ry = Math.Min(radius, visual.Bounds.Height / 2) * bounds.Height / visual.Bounds.Height;
            // One physical pixel preserves the antialiased edge; no DIP-sized invisible margin.
            shapes.Add(new RegionShape(
                (int)Math.Floor(bounds.Left * dpi) - 1,
                (int)Math.Floor(bounds.Top * dpi) - 1,
                (int)Math.Ceiling(bounds.Right * dpi) + 1,
                (int)Math.Ceiling(bounds.Bottom * dpi) + 1,
                (int)Math.Ceiling(rx * dpi * 2), (int)Math.Ceiling(ry * dpi * 2)));
        }

        if (hwnd == _previousHandle && _previous != null && shapes.SequenceEqual(_previous)) return;
        var region = CreateRectRgn(0, 0, 0, 0);
        if (region == IntPtr.Zero) return;
        try
        {
            foreach (var shape in shapes)
            {
                var part = CreateRoundRectRgn(shape.Left, shape.Top, shape.Right, shape.Bottom,
                    shape.EllipseWidth, shape.EllipseHeight);
                if (part == IntPtr.Zero) return;
                try
                {
                    if (CombineRgn(region, region, part, 2 /* RGN_OR */) == 0) return;
                }
                finally { DeleteObject(part); }
            }
            // SetWindowRgn takes ownership only on success. Do not delete or reuse that handle.
            if (SetWindowRgn(hwnd, region, true) == 0) return;
            region = IntPtr.Zero;
            _previous = shapes;
            _previousHandle = hwnd;
        }
        finally
        {
            if (region != IntPtr.Zero) DeleteObject(region);
        }
    }

    private readonly record struct RegionShape(int Left, int Top, int Right, int Bottom,
        int EllipseWidth, int EllipseHeight);

    [DllImport("gdi32.dll")]
    private static extern IntPtr CreateRectRgn(int left, int top, int right, int bottom);
    [DllImport("gdi32.dll")]
    private static extern IntPtr CreateRoundRectRgn(int left, int top, int right, int bottom,
        int ellipseWidth, int ellipseHeight);
    [DllImport("gdi32.dll")]
    private static extern int CombineRgn(IntPtr dest, IntPtr source1, IntPtr source2, int mode);
    [DllImport("gdi32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool DeleteObject(IntPtr obj);
    [DllImport("user32.dll")]
    private static extern int SetWindowRgn(IntPtr hwnd, IntPtr region,
        [MarshalAs(UnmanagedType.Bool)] bool redraw);
}
