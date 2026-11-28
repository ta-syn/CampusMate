namespace CampusMate.Tests;

/// <summary>
/// Serializes tests that construct DI containers sharing the process-wide
/// <see cref="Avalonia.Application.Current"/> instance (e.g., <see cref="Services.ThemeService"/>).
/// </summary>
[CollectionDefinition("AvaloniaUiState", DisableParallelization = true)]
public sealed class AvaloniaUiStateCollection
{
}