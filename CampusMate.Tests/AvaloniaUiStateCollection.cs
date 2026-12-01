namespace CampusMate.Tests;

/// <summary>
/// Serializes tests that construct DI containers sharing the process-wide
/// <see cref="Avalonia.Application.Current"/> instance (e.g., <see cref="Services.ThemeService"/>).
/// </summary>
[CollectionDefinition("AvaloniaUiState", DisableParallelization = true)]
[System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "CA1711:Identifiers should not have incorrect suffix", Justification = "xUnit [CollectionDefinition] fixture marker type.")]
public sealed class AvaloniaUiStateCollection
{
}
