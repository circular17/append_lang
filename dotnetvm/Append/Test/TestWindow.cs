using Append.Drawings;

namespace Append.Test
{
    /// <summary>
    /// Writes what it is asked to draw, and is closed after some images. Each one lasts half a second.
    /// </summary>
    internal class TestWindow(int imageCount, Action<string> write) : IDrawingWindow
    {
        private int _count;

        public bool IsClosed => _count == imageCount;
        public double Time => _count * 0.5;

        public void Draw(IReadOnlyList<Drawing> drawings)
        {
            _count++;
            write(string.Join(", ", drawings) + "\n");
        }

        public void Dispose() => write("closed\n");
    }
}
