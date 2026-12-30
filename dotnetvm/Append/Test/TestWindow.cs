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

        /// <summary>
        /// The right key is held from the second image, and there is a click on the third one
        /// </summary>
        public WindowInput ReadInput()
        {
            WindowKey right = new("right");
            var size = canvas.PlaceIn(new(900, 900)).Size;
            return _count switch
            {
                0 => new([], [], new(0, 0), false, size),
                1 => new([right, new("letter", 'q')], [right, new("digit", 4)], new(3, 4), false, size),
                _ => new([right], [], new(5, 6), true, size)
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
