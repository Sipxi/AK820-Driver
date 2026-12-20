namespace Ak820Driver.App.ViewModels;

/// <summary>A page reachable from the sidebar.</summary>
/// <param name="title">Name shown in the sidebar and as the page heading.</param>
/// <param name="glyph">Small symbol shown next to the title.</param>
public abstract class PageViewModel(string title, string glyph) : ViewModelBase
{
    public string Title { get; } = title;

    public string Glyph { get; } = glyph;
}
