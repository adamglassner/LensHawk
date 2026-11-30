using System.Windows.Input;

namespace LensHawk.Views;

/// <summary>A page that handles its own keyboard shortcuts (Library's rating keys, Develop's arrow keys).
/// MainWindow gives it the first look at every key press.</summary>
public interface IKeyPage
{
    /// <summary>Returns true if the page used the key.</summary>
    bool HandleKeyDown(KeyEventArgs e);
}
