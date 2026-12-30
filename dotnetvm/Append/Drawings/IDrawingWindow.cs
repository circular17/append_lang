namespace Append.Drawings
{
    /// <summary>
    /// Window that shows drawings, until it is disposed
    /// </summary>
    internal interface IDrawingWindow : IDisposable
    {
        /// <summary>
        /// Whether the user has asked to close it
        /// </summary>
        bool IsClosed { get; }

        /// <summary>
        /// Number of seconds since the first time it was read
        /// </summary>
        double Time { get; }

        /// <summary>
        /// Size of what is visible, in units of the canvas
        /// </summary>
        Point CanvasSize { get; }

        /// <summary>
        /// Tells what happened on the keyboard and the mouse since the last time something was drawn
        /// </summary>
        WindowInput ReadInput();

        /// <summary>
        /// Replaces what is shown, and waits until something else can be shown
        /// </summary>
        void Draw(IReadOnlyList<Drawing> drawings);
    }
}
