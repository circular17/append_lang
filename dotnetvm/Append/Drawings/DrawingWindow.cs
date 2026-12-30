using System.Diagnostics;
using System.Numerics;
using System.Runtime.InteropServices;
using System.Text;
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

        public DrawingWindow(Point size, string title, bool isAnimated)
        {
            if (_isOpen)
                throw new RunException("There is already a window. Close it before opening another one.");
            try
            {
                Raylib.SetTraceLogLevel(TraceLogLevel.None);
                Raylib.SetConfigFlags(ConfigFlags.Msaa4xHint | ConfigFlags.VSyncHint | ConfigFlags.HighDpiWindow);
                Raylib.InitWindow((int)size.X, (int)size.Y, title);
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

        private static readonly Dictionary<KeyboardKey, WindowKey> _keys = new()
        {
            [KeyboardKey.Left] = new("left"),
            [KeyboardKey.Right] = new("right"),
            [KeyboardKey.Up] = new("up"),
            [KeyboardKey.Down] = new("down"),
            [KeyboardKey.Space] = new("space"),
            [KeyboardKey.Enter] = new("enter"),
            [KeyboardKey.KpEnter] = new("enter"),
            [KeyboardKey.Backspace] = new("backspace"),
            [KeyboardKey.Tab] = new("tab"),
            [KeyboardKey.LeftShift] = new("shift"),
            [KeyboardKey.RightShift] = new("shift"),
            [KeyboardKey.LeftControl] = new("control"),
            [KeyboardKey.RightControl] = new("control"),
            [KeyboardKey.LeftAlt] = new("alt"),
            [KeyboardKey.RightAlt] = new("alt")
        };

        private static readonly KeyboardKey[] _allKeys = [.. Enum.GetValues<KeyboardKey>().Where(k => k != KeyboardKey.Null).Distinct()];

        public WindowInput ReadInput()
        {
            List<KeyboardKey> pressed = [];
            for (var key = (KeyboardKey)Raylib.GetKeyPressed(); key != KeyboardKey.Null; key = (KeyboardKey)Raylib.GetKeyPressed())
                pressed.Add(key);
            return new(ToKeys(_allKeys.Where(k => Raylib.IsKeyDown(k))), ToKeys(pressed),
                new(Raylib.GetMouseX(), Raylib.GetMouseY()), Raylib.IsMouseButtonPressed(MouseButton.Left));
        }

        private static WindowKey[] ToKeys(IEnumerable<KeyboardKey> keys) => [.. keys.Select(FindKey).OfType<WindowKey>().Distinct()];

        /// <summary>
        /// The function of Raylib_cs gives a pointer, which would need unsafe code
        /// </summary>
        [DllImport(Raylib.NativeLibName, CallingConvention = CallingConvention.Cdecl)]
        private static extern nint GetKeyName(KeyboardKey key);

        /// <returns>The key, or null if there is no name for it</returns>
        private static WindowKey? FindKey(KeyboardKey key)
        {
            if (_keys.TryGetValue(key, out var known))
                return known;
            if (key is >= KeyboardKey.Zero and <= KeyboardKey.Nine)
                return new(GameFunctions.Digit, key - KeyboardKey.Zero);
            if (key is >= KeyboardKey.Kp0 and <= KeyboardKey.Kp9)
                return new(GameFunctions.Digit, key - KeyboardKey.Kp0);
            // Raylib gives the place of the key on an American keyboard, but its name is the one of the actual keyboard
            return (Marshal.PtrToStringUTF8(GetKeyName(key)) ?? "").EnumerateRunes().ToArray() is [var rune] && Rune.IsLetter(rune)
                ? new(GameFunctions.Letter, Rune.ToLowerInvariant(rune).Value) : null;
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
