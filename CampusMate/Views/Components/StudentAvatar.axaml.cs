using System;
using System.IO;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media.Imaging;

namespace CampusMate.Views.Components;

/// <summary>
/// Reusable avatar badge displaying either the student's uploaded device photo (cropped cleanly)
/// or their obsidian initials fallback, disposing unmanaged bitmap resources deterministically.
/// </summary>
public partial class StudentAvatar : UserControl
{
    public static readonly StyledProperty<byte[]?> AvatarDataProperty =
        AvaloniaProperty.Register<StudentAvatar, byte[]?>(nameof(AvatarData));

    public static readonly StyledProperty<string?> InitialsProperty =
        AvaloniaProperty.Register<StudentAvatar, string?>(nameof(Initials), "ST");

    public static readonly StyledProperty<double> AvatarSizeProperty =
        AvaloniaProperty.Register<StudentAvatar, double>(nameof(AvatarSize), 56);

    public static readonly StyledProperty<CornerRadius> AvatarCornerRadiusProperty =
        AvaloniaProperty.Register<StudentAvatar, CornerRadius>(nameof(AvatarCornerRadius), new CornerRadius(28));

    public static readonly StyledProperty<double> InitialsFontSizeProperty =
        AvaloniaProperty.Register<StudentAvatar, double>(nameof(InitialsFontSize), 19);

    private Bitmap? _ownedBitmap;

    public StudentAvatar()
    {
        InitializeComponent();
    }

    public byte[]? AvatarData
    {
        get => GetValue(AvatarDataProperty);
        set => SetValue(AvatarDataProperty, value);
    }

    public string? Initials
    {
        get => GetValue(InitialsProperty);
        set => SetValue(InitialsProperty, value);
    }

    public double AvatarSize
    {
        get => GetValue(AvatarSizeProperty);
        set => SetValue(AvatarSizeProperty, value);
    }

    public CornerRadius AvatarCornerRadius
    {
        get => GetValue(AvatarCornerRadiusProperty);
        set => SetValue(AvatarCornerRadiusProperty, value);
    }

    public double InitialsFontSize
    {
        get => GetValue(InitialsFontSizeProperty);
        set => SetValue(InitialsFontSizeProperty, value);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == AvatarDataProperty)
        {
            RefreshBitmap();
        }
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        if (_ownedBitmap is null && AvatarData is { Length: > 0 })
        {
            RefreshBitmap();
        }
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromVisualTree(e);
        ReleaseOwnedBitmap();
    }

    private void RefreshBitmap()
    {
        ReleaseOwnedBitmap();

        var bytes = AvatarData;
        if (bytes is not { Length: > 0 })
        {
            AvatarImage.IsVisible = false;
            InitialsText.IsVisible = true;
            return;
        }

        try
        {
            using var stream = new MemoryStream(bytes, writable: false);
            var bitmap = new Bitmap(stream);
            _ownedBitmap = bitmap;
            AvatarImage.Source = bitmap;
            AvatarImage.IsVisible = true;
            InitialsText.IsVisible = false;
        }
        catch
        {
            ReleaseOwnedBitmap();
            AvatarImage.IsVisible = false;
            InitialsText.IsVisible = true;
        }
    }

    private void ReleaseOwnedBitmap()
    {
        if (AvatarImage is not null)
        {
            AvatarImage.Source = null;
        }

        _ownedBitmap?.Dispose();
        _ownedBitmap = null;
    }
}
