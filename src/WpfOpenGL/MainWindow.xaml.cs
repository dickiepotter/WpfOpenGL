using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using OpenTK.Graphics.OpenGL;
using OpenTK.Wpf;
using WpfOpenGL.Core;
using WpfOpenGL.Demos;

namespace WpfOpenGL;

/// <summary>
/// Hosts a single <see cref="GLWpfControl"/> and lets the user switch between the ported demos. All GL
/// work — including a demo's one-time <see cref="IGlDemo.Load"/> — happens inside the render callback,
/// where the GL context is guaranteed to be current.
/// </summary>
public partial class MainWindow : Window
{
    private readonly IReadOnlyList<IGlDemo> _demos =
    [
        new ColourCubeDemo(),
        new TexturedCubeDemo(),
        new TextureLibraryCubeDemo(),
        new TexturedSquareDemo(),
        new TexturedSphereDemo(),
    ];

    private readonly Stopwatch _clock = Stopwatch.StartNew();
    private IGlDemo? _current;
    private IGlDemo _pending;

    private string? _capturePath;
    private int _framesUntilCapture;

    /// <summary>Number of GL render callbacks received (diagnostic for headless capture).</summary>
    public int FrameCount { get; private set; }

    public MainWindow()
    {
        InitializeComponent();

        DemoSelector.ItemsSource = _demos;
        DemoSelector.SelectedIndex = 0;
        _pending = _demos[0];

        // A 2.1 context gives the fixed-function / immediate-mode pipeline these demos rely on.
        OpenGL.Start(new GLWpfControlSettings { MajorVersion = 2, MinorVersion = 1 });
    }

    /// <summary>Selects a demo by index (used by the headless screenshot mode).</summary>
    public void SelectDemo(int index) => DemoSelector.SelectedIndex = index;

    /// <summary>Asks the window to save the GL framebuffer to <paramref name="path"/> after warming up.</summary>
    public void RequestCapture(string path)
    {
        _capturePath = path;
        _framesUntilCapture = 30;   // let the scene render a few frames first
    }

    private void DemoSelector_OnSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (DemoSelector.SelectedItem is IGlDemo demo)
            _pending = demo;
    }

    private void OpenGL_OnRender(TimeSpan delta)
    {
        var (width, height) = PixelSize();
        FrameCount++;

        // Switch demos here, where the context is current, so Load/Unload can touch GL freely.
        if (!ReferenceEquals(_pending, _current))
        {
            _current?.Unload();
            _pending.Load();
            _current = _pending;
        }

        _current!.Render(width, height, _clock.Elapsed.TotalSeconds);

        // Capture once the control has a real size and a few frames have been drawn.
        if (_capturePath is not null && width > 0 && --_framesUntilCapture <= 0)
        {
            SaveFramebuffer(_capturePath, width, height);
            _capturePath = null;
            Application.Current.Shutdown();
        }
    }

    /// <summary>The GL control's size in device pixels (DIPs scaled by the current DPI).</summary>
    private (int Width, int Height) PixelSize()
    {
        var dpi = VisualTreeHelper.GetDpi(OpenGL);
        return ((int)Math.Ceiling(OpenGL.ActualWidth * dpi.DpiScaleX),
                (int)Math.Ceiling(OpenGL.ActualHeight * dpi.DpiScaleY));
    }

    /// <summary>
    /// Reads the rendered GL framebuffer back with <c>glReadPixels</c> and writes it as a PNG. This is
    /// the reliable way to capture OpenGL output — a WPF <c>RenderTargetBitmap</c> can't see through the
    /// control's Direct3D-interop surface.
    /// </summary>
    private void SaveFramebuffer(string path, int width, int height)
    {
        if (width <= 0 || height <= 0)
            return;

        var pixels = new byte[width * height * 4];
        GL.ReadPixels(0, 0, width, height, OpenTK.Graphics.OpenGL.PixelFormat.Bgra, PixelType.UnsignedByte, pixels);

        using var bitmap = new Bitmap(width, height, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
        var bits = bitmap.LockBits(new Rectangle(0, 0, width, height), ImageLockMode.WriteOnly, bitmap.PixelFormat);
        Marshal.Copy(pixels, 0, bits.Scan0, pixels.Length);
        bitmap.UnlockBits(bits);

        bitmap.RotateFlip(RotateFlipType.RotateNoneFlipY);   // GL origin is bottom-left

        var directory = Path.GetDirectoryName(Path.GetFullPath(path));
        if (directory is not null)
            Directory.CreateDirectory(directory);

        bitmap.Save(path, ImageFormat.Png);
        Console.WriteLine($"Captured {path} ({width}x{height})");
    }
}
