using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Threading;
using Lumivane.Core;

namespace Lumivane.App;

public sealed class MainWindow : Window
{
    readonly AppModel model;
    readonly Binder binder = new();
    int refreshQueued;
    bool alertOpen;

    public MainWindow(AppModel model, NavSection start)
    {
        this.model = model;
        Title = Brand.Name; Width = 960; Height = 692; MinWidth = 960; MinHeight = 640;
        Icon = Tray.WindowIcon();
        Ui.MainWindow = this;
        Ui.Invalidate = RequestRefresh;
        model.PropertyChanged += (_, _) => RequestRefresh();

        Content = binder.Build(() => Ui.Dynamic(() => model.Onboarded && model.HasSetup ? "main" : "onboarding",
            () => model.Onboarded && model.HasSetup ? Shell.Build(model, start) : Onboarding.Build(model)));

        // Model notifications coalesce one immediate refresh on the UI dispatcher.

        Opened += (_, _) => { ApplyAppearance(); RequestRefresh(); _ = model.BootOnceAsync(); };
    }

    void RequestRefresh()
    {
        if (Interlocked.Exchange(ref refreshQueued, 1) != 0) return;
        Dispatcher.UIThread.Post(() => { Interlocked.Exchange(ref refreshQueued, 0); Pump(); }, DispatcherPriority.Normal);
    }

    void Pump()
    {
        ApplyAppearance();
        binder.Run();
        if (model.Error is { } e && !alertOpen)
        {
            alertOpen = true;
            _ = Dialogs.Alert(this, "Something needs attention", e).ContinueWith(_ => Dispatcher.UIThread.Post(() => { model.Error = null; alertOpen = false; }));
        }
    }

    void ApplyAppearance()
    {
        var v = model.Appearance switch { Appearance.Light => ThemeVariant.Light, Appearance.Dark => ThemeVariant.Dark, _ => ThemeVariant.Default };
        if (Application.Current!.RequestedThemeVariant != v) Application.Current.RequestedThemeVariant = v;
    }
}
