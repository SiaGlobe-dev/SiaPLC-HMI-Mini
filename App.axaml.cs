/* MIT License · Copyright (c) 2026 Elena Me · SiaPLC-HMI-Mini (SiaGlobe, SiaPLC) · Source: https://siaplc.ru · MANIFEST-CODE-MIT */
using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using System.IO;
using SiaPLC.FbdMini.Services;

namespace SiaPLC.HmiMini;

public partial class App : Application
{
    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            // Штатная оболочка, темы, шрифты и настройки — SiaGlobe.UI.Kit.
            // Пресеты прикладного холста остаются данными в web/color-presets.
            UiSettingsStore.Load(AppContext.BaseDirectory);
            ThemeManager.Initialize(Path.Combine(AppContext.BaseDirectory, "web", "color-presets"));
            string kitMode = BuildInfo.Full.Contains('+') ? BuildInfo.Full[(BuildInfo.Full.IndexOf('+') + 1)..] : "release";
            KitUi.Initialize(AppConfig.ProgramId, AppConfig.Version, kitMode);
            desktop.MainWindow = new MainWindow();
        }

        base.OnFrameworkInitializationCompleted();
    }
}
