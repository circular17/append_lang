using System.Diagnostics;
using System.Numerics;
using Raylib_cs;

namespace Append.Drawings
{
    /// <summary>
    /// Shows drawings in a window, with the library Raylib
    /// </summary>
    internal class DrawingWindow : IDrawingWindow
    {
        private static readonly string[] _fonts =
        [
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Fonts), "segoeui.ttf"),
            "/System/Library/Fonts/Supplemental/Arial.ttf",
            "/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf",
            "/usr/share/fonts/TTF/DejaVuSans.ttf",
            "/usr/share/fonts/dejavu-sans-fonts/DejaVuSans.ttf"
        ];

        /// <summary>
        /// Raylib uses the height of the line and not the size of the letters
        /// </summary>
        private const double LineHeight = TextDrawing.Size * 1.33;

        private static bool _isOpen; // Raylib only has one window

        private readonly Stopwatch _clock = new();

        private readonly HashSet<int> _characters = [.. Enumerable.Range(' ', '~' - ' ' + 1)];
        private Font? _font;

        public DrawingWindow(Point size, bool isAnimated)
        {
            if (_isOpen)
                throw new RunException("There is already a window. Close it before opening another one.");
            try
            {
                Raylib.SetTraceLogLevel(TraceLogLevel.None);
                Raylib.SetConfigFlags(ConfigFlags.Msaa4xHint | ConfigFlags.VSyncHint | ConfigFlags.HighDpiWindow);
                Raylib.InitWindow((int)size.X, (int)size.Y, "append");
            }
            catch (Exception e) when (e is DllNotFoundException or BadImageFormatException)
            {
                throw new RunException("There is no way to open a window on this system. To write a file instead, use 'svg'.");
            }
            if (!Raylib.IsWindowReady())
                throw new RunException("The window cannot be opened. To write a file instead, use 'svg'.");
            _isOpen = true;
            if (isAnimated)
            {
                // the screen does not always make the program wait, for example when the window is hidden
                var rate = Raylib.GetMonitorRefreshRate(Raylib.GetCurrentMonitor());
                Raylib.SetTargetFPS(rate > 0 ? rate : 60);
            }
            else
                Raylib.EnableEventWaiting(); // nothing changes, so it is only drawn again when it is needed
        }

        public bool IsClosed => Raylib.WindowShouldClose();

        public double Time
        {
            get
            {
                var time = _clock.Elapsed.TotalSeconds;
                _clock.Start();
                return time;
            }
        }

        public void Draw(IReadOnlyList<Drawing> drawings)
        {
            var font = FindFont(drawings);
            Raylib.BeginDrawing();
            Raylib.ClearBackground(Color.White);
            foreach (var drawing in drawings)
                Draw(drawing, font);
            Raylib.EndDrawing();
        }

        public void Dispose()
        {
            if (_font is Font font)
                Raylib.UnloadFont(font);
            Raylib.DisableEventWaiting();
            Raylib.SetTargetFPS(0);
            Raylib.CloseWindow();
            _isOpen = false;
        }

        /// <summary>
        /// Loads the characters that are used, as the font of Raylib only has the ones of English
        /// </summary>
        private Font FindFont(IReadOnlyList<Drawing> drawings)
        {
            var count = _characters.Count;
            foreach (var text in drawings.OfType<TextDrawing>())
                foreach (var rune in text.Text.EnumerateRunes())
                    _characters.Add(rune.Value);
            if (_font is Font font && _characters.Count == count)
                return font;
            if (_fonts.FirstOrDefault(File.Exists) is not string file)
                return Raylib.GetFontDefault();
            if (_font is Font previous)
                Raylib.UnloadFont(previous);
            int[] characters = [.. _characters];
            var loaded = Raylib.LoadFontEx(file, (int)Math.Round(LineHeight * Raylib.GetWindowScaleDPI().Y), characters, characters.Length);
            Raylib.SetTextureFilter(loaded.Texture, TextureFilter.Bilinear);
            _font = loaded;
            return loaded;
        }

        private static void Draw(Drawing drawing, Font font)
        {
            var color = new Color(drawing.Color.Red, drawing.Color.Green, drawing.Color.Blue, (byte)255);
            var position = ToVector(drawing.Position);
            switch (drawing)
            {
                case Circle circle:
                    var radius = (float)Math.Abs(circle.Radius);
                    Raylib.DrawCircleSector(position, radius, 0, 360, (int)Math.Clamp(radius, 36, 360), color);
                    break;
                case Rectangle rectangle:
                    var end = ToVector(rectangle.Position + rectangle.Size);
                    Raylib.DrawRectangleV(Vector2.Min(position, end), Vector2.Abs(end - position), color);
                    break;
                case Line line:
                    Raylib.DrawLineEx(position, ToVector(line.End), (float)Line.Thickness, color);
                    break;
                case TextDrawing text:
                    Raylib.DrawTextEx(font, text.Text, position, (float)LineHeight, 0, color);
                    break;
                default:
                    throw new NotSupportedException(drawing.GetType().Name);
            }
        }

        private static Vector2 ToVector(Point point) => new((float)point.X, (float)point.Y);
    }
}
