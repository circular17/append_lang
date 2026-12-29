using Append.Pictures;

namespace Append.Test
{
    /// <summary>
    /// Writes what it is asked to draw, and is closed after some images. Each one lasts half a second.
    /// </summary>
    internal class TestWindow(int imageCount, Action<string> write) : IPictureWindow
    {
        private int _count;

        public bool IsClosed => _count == imageCount;
        public double Time => _count * 0.5;

        public void Draw(IReadOnlyList<Picture> pictures)
        {
            _count++;
            write(string.Join(", ", pictures) + "\n");
        }

        public void Dispose() => write("closed\n");
    }
}
