using System.Windows.Media;

namespace DynamicIsland.App;

/// <summary>Display wrapper for one stashed window in the island panel.</summary>
internal sealed class StashItemViewModel
{
    public required IntPtr Handle { get; init; }

    public required string Title { get; init; }

    public required ImageSource Icon { get; init; }
}

