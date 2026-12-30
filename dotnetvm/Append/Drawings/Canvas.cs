namespace Append.Drawings
{
    /// <summary>
    /// Coordinates that are available to draw in a window
    /// </summary>
    internal abstract record Canvas
    {
        /// <summary>
        /// Finds where the canvas goes in an area, given in units of 1/96 inch
        /// </summary>
        public abstract CanvasPlacement PlaceIn(Point area);

        /// <summary>
        /// Biggest size of a window that shows only the canvas
        /// </summary>
        public abstract Point FindWindowSize(Point available);
    }

    /// <summary>
    /// Canvas with a fixed size, enlarged or reduced to be entirely visible: "#fit (800, 600)"
    /// </summary>
    internal record FitCanvas(Point Size) : Canvas
    {
        public override CanvasPlacement PlaceIn(Point area)
        {
            var scale = FindScale(area);
            return new(scale, new((area.X - Size.X * scale) / 2, (area.Y - Size.Y * scale) / 2), Size);
        }

        public override Point FindWindowSize(Point available)
        {
            var scale = FindScale(available);
            return new(Size.X * scale, Size.Y * scale);
        }

        public override string ToString() => $"#{GameFunctions.Fit} {Size}";

        private double FindScale(Point area) => Math.Min(area.X / Size.X, area.Y / Size.Y);
    }

    /// <summary>
    /// Canvas that fills the window, with this number of units per inch: "#dpi 96"
    /// </summary>
    internal record DpiCanvas(double Dpi) : Canvas
    {
        public override CanvasPlacement PlaceIn(Point area)
        {
            var scale = WindowOptions.Dpi / Dpi;
            return new(scale, new(0, 0), new(area.X / scale, area.Y / scale));
        }

        public override Point FindWindowSize(Point available) => available;

        public override string ToString() => $"#dpi {Drawing.Format(Dpi)}";
    }

    /// <param name="Scale">Size of a unit of the canvas</param>
    /// <param name="Offset">Top left corner of the canvas</param>
    /// <param name="Size">Size of the canvas, in its own units</param>
    internal readonly record struct CanvasPlacement(double Scale, Point Offset, Point Size)
    {
        public Point ToWindow(Point point) => new(Offset.X + point.X * Scale, Offset.Y + point.Y * Scale);

        public Point FromWindow(Point point) => new((point.X - Offset.X) / Scale, (point.Y - Offset.Y) / Scale);
    }

    /// <param name="IsAnimated">Whether what is shown changes with time</param>
    internal record WindowOptions(string Title, Canvas Canvas, bool IsAnimated)
    {
        /// <summary>
        /// Usual number of pixels per inch, when the system does not enlarge what is shown
        /// </summary>
        public const double Dpi = 96;

        /// <summary>
        /// Part of the workspace that the window can use, if it has no given size
        /// </summary>
        public double WorkspacePart { get; init; } = 0.8;

        /// <summary>
        /// Size in units of 1/96 inch, or null
        /// </summary>
        public Point? WindowSize { get; init; }

        public bool IsFullScreen { get; init; }

        /// <summary>
        /// Size of the inside of the window
        /// </summary>
        /// <param name="workspace">Size that is available on the screen, in units of 1/96 inch</param>
        public Point FindWindowSize(Point workspace)
            => WindowSize ?? Canvas.FindWindowSize(new(workspace.X * WorkspacePart, workspace.Y * WorkspacePart));
    }
}
