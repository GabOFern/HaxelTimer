using System.Diagnostics;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Interop;
using System.Windows.Threading;
using FluentAssertions;
using HaxelTimer.App;
using WinForms = System.Windows.Forms;

[assembly: CollectionBehavior(DisableTestParallelization = true)]

namespace HaxelTimer.App.Tests;

internal static class WpfTestHost
{
    private const BindingFlags PrivateInstance = BindingFlags.Instance | BindingFlags.NonPublic;
    private const int SwRestore = 9;
    private const int SwMinimize = 6;
    private const uint WmClose = 0x0010;
    private const int GwlExStyle = -20;
    private const int WsExToolWindow = 0x00000080;

    private static readonly Lazy<Dispatcher> UiDispatcher = new(StartUiThread);

    private static Dispatcher StartUiThread()
    {
        var ready = new TaskCompletionSource<Dispatcher>(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            try
            {
                // O ícone da MainWindow usa um URI relativo ao assembly principal.
                var resourceAssembly = typeof(Application).GetField("_resourceAssembly", BindingFlags.Static | BindingFlags.NonPublic)
                    ?? throw new MissingFieldException(typeof(Application).FullName, "_resourceAssembly");
                resourceAssembly.SetValue(null, typeof(HaxelTimer.App.App).Assembly);

                var app = new HaxelTimer.App.App { ShutdownMode = ShutdownMode.OnExplicitShutdown };
                app.InitializeComponent();
                // O WPF dispara Startup ao iniciar o dispatcher; cada teste cria sua própria janela.
                var startupUri = typeof(Application).GetField("_startupUri", PrivateInstance)
                    ?? throw new MissingFieldException(typeof(Application).FullName, "_startupUri");
                startupUri.SetValue(app, null);
                app.ShutdownMode = ShutdownMode.OnExplicitShutdown;

                var dispatcher = Dispatcher.CurrentDispatcher;
                SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext(dispatcher));
                ready.SetResult(dispatcher);
                Dispatcher.Run();
            }
            catch (Exception ex)
            {
                if (!ready.TrySetException(ex))
                    throw;
            }
        })
        {
            IsBackground = true,
            Name = "HaxelTimer WPF tests"
        };
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        return ready.Task.GetAwaiter().GetResult();
    }

    public static void WithWindow(Action<MainWindow> test, WindowState initialState = WindowState.Normal)
    {
        var dispatcher = UiDispatcher.Value;
        var operation = dispatcher.InvokeAsync(() =>
        {
            Thread.CurrentThread.GetApartmentState().Should().Be(ApartmentState.STA);
            var window = new MainWindow();
            var closed = false;
            window.Closed += (_, _) => closed = true;

            try
            {
                window.Show();
                Pump();
                window.WindowState = initialState;
                Pump();
                AssertRestored(window, initialState);
                test(window);
            }
            finally
            {
                try
                {
                    if (!closed)
                        window.Close();
                }
                finally
                {
                    Field<DispatcherTimer>(window, "_uiTimer").Stop();
                    Field<WinForms.NotifyIcon?>(window, "_trayIcon")?.Dispose();
                    Pump();
                }
            }
        });

        if (Task.WhenAny(operation.Task, Task.Delay(TimeSpan.FromSeconds(30))).GetAwaiter().GetResult() != operation.Task)
            throw new TimeoutException("O teste da janela WPF excedeu o tempo limite.");

        operation.Task.GetAwaiter().GetResult();
    }

    public static void Pump(int milliseconds = 50)
    {
        var frame = new DispatcherFrame();
        var timer = new DispatcherTimer(DispatcherPriority.Background)
        {
            Interval = TimeSpan.FromMilliseconds(milliseconds)
        };
        timer.Tick += (_, _) =>
        {
            timer.Stop();
            frame.Continue = false;
        };
        timer.Start();
        try
        {
            Dispatcher.PushFrame(frame);
        }
        finally
        {
            timer.Stop();
        }
    }

    public static void PumpUntil(Func<bool> condition, int timeoutMilliseconds = 5000)
    {
        var watch = Stopwatch.StartNew();
        while (!condition() && watch.ElapsedMilliseconds < timeoutMilliseconds)
            Pump();
    }

    public static void Minimize(MainWindow window, bool native = false)
    {
        if (native)
            ShowWindow(Handle(window), SwMinimize);
        else
            window.WindowState = WindowState.Minimized;
        Pump();
    }

    public static void Restore(MainWindow window)
    {
        ShowWindow(Handle(window), SwRestore);
        Pump();
    }

    public static void CloseNatively(MainWindow window)
    {
        SendMessage(Handle(window), WmClose, IntPtr.Zero, IntPtr.Zero);
        Pump();
    }

    public static void AssertMinimized(MainWindow window)
    {
        window.WindowState.Should().Be(WindowState.Minimized);
        AssertInTaskbar(window);
        IsIconic(Handle(window)).Should().BeTrue();
    }

    public static void AssertRestored(MainWindow window, WindowState expected)
    {
        window.WindowState.Should().Be(expected);
        AssertInTaskbar(window);
        IsIconic(Handle(window)).Should().BeFalse();
        IsZoomed(Handle(window)).Should().Be(expected == WindowState.Maximized);
    }

    private static void AssertInTaskbar(MainWindow window)
    {
        window.Visibility.Should().Be(Visibility.Visible);
        window.ShowInTaskbar.Should().BeTrue();
        IsWindowVisible(Handle(window)).Should().BeTrue();
        (GetWindowLong(Handle(window), GwlExStyle) & WsExToolWindow).Should().Be(0);
    }

    public static T Field<T>(MainWindow window, string name) =>
        (T)GetField(name).GetValue(window)!;

    public static void SetField(MainWindow window, string name, object? value) =>
        GetField(name).SetValue(window, value);

    public static WinForms.NotifyIcon Tray(MainWindow window)
    {
        var tray = Field<WinForms.NotifyIcon?>(window, "_trayIcon");
        tray.Should().NotBeNull();
        return tray!;
    }

    public static void Click(MainWindow window, string buttonName) =>
        ((Button)window.FindName(buttonName)).RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));

    public static string Text(MainWindow window, string name) =>
        ((TextBlock)window.FindName(name)).Text;

    private static FieldInfo GetField(string name) =>
        typeof(MainWindow).GetField(name, PrivateInstance)
        ?? throw new MissingFieldException(typeof(MainWindow).FullName, name);

    private static IntPtr Handle(MainWindow window) => new WindowInteropHelper(window).Handle;

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool IsWindowVisible(IntPtr hWnd);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool IsIconic(IntPtr hWnd);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool IsZoomed(IntPtr hWnd);

    [DllImport("user32.dll", EntryPoint = "GetWindowLongW")]
    private static extern int GetWindowLong(IntPtr hWnd, int nIndex);

    [DllImport("user32.dll", EntryPoint = "SendMessageW")]
    private static extern IntPtr SendMessage(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);
}
