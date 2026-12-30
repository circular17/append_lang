using Append.Drawings;

namespace Append.Test
{
    /// <summary>
    /// Writes what it is asked to draw, and is closed after some images. Each one lasts half a second.
    /// </summary>
    internal class TestWindow(int imageCount, Action<string> write, Canvas canvas) : IDrawingWindow
    {
        private int _count;

        public bool IsClosed => _count == imageCount;
        public double Time => _count * 0.5;
        public Point CanvasSize => canvas.PlaceIn(new(900, 900)).Size;

        /// <summary>
        /// The right key is held from the second image, and there is a click on the third one
        /// </summary>
        public WindowInput ReadInput()
        {
            WindowKey right = new("right");
            return _count switch
            {
                0 => new([], [], new(0, 0), false, CanvasSize),
                1 => new([right, new("letter", 'q')], [right, new("digit", 4)], new(3, 4), false, CanvasSize),
                _ => new([right], [], new(5, 6), true, CanvasSize)
            };
        }

        public void Draw(IReadOnlyList<Drawing> drawings)
        {
            _count++;
            write(string.Join(", ", drawings) + "\n");
        }

        public void Dispose() => write("closed\n");
    }
}
