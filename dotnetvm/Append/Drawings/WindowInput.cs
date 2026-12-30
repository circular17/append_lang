namespace Append.Drawings
{
    /// <summary>
    /// Key of the keyboard: a tag like "left", or "letter" and "digit" with their content
    /// </summary>
    /// <param name="Content">Code point of the letter, or value of the digit</param>
    internal readonly record struct WindowKey(string TagName, long? Content = null);

    /// <summary>
    /// What the user does with the keyboard and the mouse
    /// </summary>
    /// <param name="Held">Keys that are down</param>
    /// <param name="Pressed">Keys that went down since the previous image</param>
    /// <param name="Mouse">Position in the canvas</param>
    /// <param name="IsClicked">Whether the main button went down since the previous image</param>
    /// <param name="CanvasSize">Size of what is visible, in units of the canvas</param>
    internal record WindowInput(IReadOnlyList<WindowKey> Held, IReadOnlyList<WindowKey> Pressed, Point Mouse, bool IsClicked, Point CanvasSize);
}
