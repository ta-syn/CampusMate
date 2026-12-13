using System;
using System.Threading;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Styling;
using Avalonia.Threading;
using CampusMate.Infrastructure;
using CampusMate.Models;
using CampusMate.Services;

namespace CampusMate.Views.Components;

/// <summary>
/// Full-window atmospheric Glass backdrop host that renders pre-blurred Skia studio scenes or custom wallpapers
/// behind CampusMate's translucent surfaces, with smart bitmap caching and smooth throttled slider redraws.
/// </summary>
public sealed class GlassBackdropView : Control, IDisposable
{
    private IThemeService? _themeService;
    private WriteableBitmap? _cachedBitmap;
    private GlassBackdropRenderer.RenderKey? _cachedKey;
    private DispatcherTimer? _highResRefineTimer;
    private CancellationTokenSource? _renderCts;
    private bool _renderQueued;
    private bool _fullScreenOsFallback;
    private int _renderGeneration;

    static GlassBackdropView()
    {
        AffectsRender<GlassBackdropView>(BoundsProperty);
    }

    public GlassBackdropView()
    {
        IsHitTestVisible = false;
        IsVisible = false;
    }

    public void AttachThemeService(IThemeService themeService)
    {
        ArgumentNullException.ThrowIfNull(themeService);
        DetachThemeService();

        _themeService = themeService;
        _themeService.ThemeChanged += OnAnyThemeChanged;
        _themeService.ColorThemeChanged += OnColorThemeChanged;
        _themeService.GlassThemeChanged += OnGlassThemeChanged;

        ActualThemeVariantChanged += OnActualThemeVariantChanged;
        ScheduleBackdropRefresh(allowFastPreview: false);
    }

    public void SetFullScreenOsFallback(bool enabled)
    {
        if (_fullScreenOsFallback == enabled)
        {
            return;
        }

        _fullScreenOsFallback = enabled;
        ScheduleBackdropRefresh(allowFastPreview: false);
    }

    public void DetachThemeService()
    {
        if (_themeService is not null)
        {
            _themeService.ThemeChanged -= OnAnyThemeChanged;
            _themeService.ColorThemeChanged -= OnColorThemeChanged;
            _themeService.GlassThemeChanged -= OnGlassThemeChanged;
            _themeService = null;
        }

        ActualThemeVariantChanged -= OnActualThemeVariantChanged;
        _highResRefineTimer?.Stop();
        _renderCts?.Cancel();
        _renderCts?.Dispose();
        _renderCts = null;
        _cachedBitmap?.Dispose();
        _cachedBitmap = null;
        _cachedKey = null;
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromVisualTree(e);
        DetachThemeService();
    }

    public void Dispose() => DetachThemeService();

    protected override void OnSizeChanged(SizeChangedEventArgs e)
    {
        base.OnSizeChanged(e);
        if (_themeService is { IsGlassEnabled: true } &&
            (!_themeService.CurrentGlassSettings.UsesOsDesktopBackdrop || _fullScreenOsFallback))
        {
            ScheduleBackdropRefresh(allowFastPreview: true);
        }
    }

    public override void Render(DrawingContext context)
    {
        if (_cachedBitmap is null || Bounds.Width <= 1 || Bounds.Height <= 1)
        {
            return;
        }

        var srcRect = new Rect(0, 0, _cachedBitmap.PixelSize.Width, _cachedBitmap.PixelSize.Height);
        var destRect = new Rect(0, 0, Bounds.Width, Bounds.Height);
        context.DrawImage(_cachedBitmap, srcRect, destRect);
    }

    private void OnAnyThemeChanged(AppThemeMode _) => ScheduleBackdropRefresh(allowFastPreview: false);

    private void OnColorThemeChanged(AppColorTheme _) => ScheduleBackdropRefresh(allowFastPreview: false);

    private void OnGlassThemeChanged(GlassThemeSettings _) => ScheduleBackdropRefresh(allowFastPreview: true);

    private void OnActualThemeVariantChanged(object? sender, EventArgs e) => ScheduleBackdropRefresh(allowFastPreview: false);

    private void ScheduleBackdropRefresh(bool allowFastPreview)
    {
        if (_themeService is null)
        {
            return;
        }

        var settings = _themeService.CurrentGlassSettings;
        var shouldRenderInApp = settings.IsEnabled && (!settings.UsesOsDesktopBackdrop || _fullScreenOsFallback);
        IsVisible = shouldRenderInApp;

        if (!shouldRenderInApp)
        {
            _highResRefineTimer?.Stop();
            _cachedBitmap?.Dispose();
            _cachedBitmap = null;
            _cachedKey = null;
            InvalidateVisual();
            return;
        }

        var effectiveSettings = _fullScreenOsFallback && settings.UsesOsDesktopBackdrop
            ? settings with
            {
                BackdropKind = GlassBackdropKind.AuroraPrism,
                CustomWallpaperPath = null
            }
            : settings;

        var (fullW, fullH) = ComputeTargetDimensions(fastPreview: false);
        var isDark = ResolveEffectiveIsDark();
        var targetKey = GlassBackdropRenderer.BuildKey(
            effectiveSettings,
            _themeService.CurrentThemeDefinition,
            isDark,
            fullW,
            fullH);

        if (_cachedKey == targetKey && _cachedBitmap is not null)
        {
            return;
        }

        // Render fast at ~0.55x resolution while sliding/resizing so sliders feel instant at 60 FPS,
        // then automatically refine to crisp full resolution once idle for 140ms.
        if (allowFastPreview)
        {
            var (previewW, previewH) = ComputeTargetDimensions(fastPreview: true);
            var previewKey = GlassBackdropRenderer.BuildKey(
                effectiveSettings,
                _themeService.CurrentThemeDefinition,
                isDark,
                previewW,
                previewH);
            StartRenderPass(previewKey);
            ScheduleHighResRefinement(targetKey);
        }
        else
        {
            _highResRefineTimer?.Stop();
            StartRenderPass(targetKey);
        }
    }

    private void ScheduleHighResRefinement(GlassBackdropRenderer.RenderKey targetKey)
    {
        _highResRefineTimer ??= new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(140) };
        _highResRefineTimer.Stop();
        _highResRefineTimer.Tick -= OnRefineTimerTick;
        _highResRefineTimer.Tick += OnRefineTimerTick;
        _highResRefineTimer.Tag = targetKey;
        _highResRefineTimer.Start();
    }

    private void OnRefineTimerTick(object? sender, EventArgs e)
    {
        _highResRefineTimer?.Stop();
        if (_highResRefineTimer?.Tag is GlassBackdropRenderer.RenderKey targetKey &&
            IsVisible &&
            _cachedKey != targetKey)
        {
            StartRenderPass(targetKey);
        }
    }

    private void StartRenderPass(GlassBackdropRenderer.RenderKey key)
    {
        if (_renderQueued && _cachedKey == key)
        {
            return;
        }

        _renderCts?.Cancel();
        _renderCts?.Dispose();
        _renderCts = new CancellationTokenSource();
        var token = _renderCts.Token;
        var generation = Interlocked.Increment(ref _renderGeneration);
        _renderQueued = true;

        // If the visual tree hasn't measured bounds yet (startup), render synchronously once so first frame has zero flash.
        if (_cachedBitmap is null && Bounds.Width <= 1)
        {
            try
            {
                var initial = GlassBackdropRenderer.RenderWriteableBitmap(key);
                ApplyRenderedBitmap(key, initial, generation);
            }
            catch
            {
                _renderQueued = false;
            }
            return;
        }

        _ = System.Threading.Tasks.Task.Run(() =>
        {
            if (token.IsCancellationRequested)
            {
                return;
            }

            var rendered = GlassBackdropRenderer.RenderWriteableBitmap(key);
            if (token.IsCancellationRequested)
            {
                rendered.Dispose();
                return;
            }

            Dispatcher.UIThread.Post(() => ApplyRenderedBitmap(key, rendered, generation), DispatcherPriority.Render);
        }, token);
    }

    private void ApplyRenderedBitmap(
        GlassBackdropRenderer.RenderKey key,
        WriteableBitmap bitmap,
        int generation)
    {
        _renderQueued = false;
        if (generation != _renderGeneration || !IsVisible)
        {
            bitmap.Dispose();
            return;
        }

        _cachedBitmap?.Dispose();
        _cachedBitmap = bitmap;
        _cachedKey = key;
        InvalidateVisual();
    }

    private (int Width, int Height) ComputeTargetDimensions(bool fastPreview)
    {
        var w = Bounds.Width > 16 ? Bounds.Width : 1200;
        var h = Bounds.Height > 16 ? Bounds.Height : 760;

        var scale = fastPreview ? 0.55 : 0.90;
        var quantizedW = Math.Clamp((int)(Math.Round((w * scale) / 32.0) * 32.0), 320, 2560);
        var quantizedH = Math.Clamp((int)(Math.Round((h * scale) / 32.0) * 32.0), 224, 1440);
        return (quantizedW, quantizedH);
    }

    private bool ResolveEffectiveIsDark()
    {
        if (Application.Current is { } app)
        {
            return app.ActualThemeVariant == ThemeVariant.Dark;
        }

        return _themeService?.IsDarkTheme ?? false;
    }
}
