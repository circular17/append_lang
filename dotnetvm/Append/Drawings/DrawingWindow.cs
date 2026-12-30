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

        /// <summary>
        /// Height of the title of a window, which is not part of its size
        /// </summary>
        private const double TitleHeight = 32;

        private static bool _isOpen; // Raylib only has one window

        private readonly Stopwatch _clock = new();
        private readonly Canvas _canvas;

        private readonly HashSet<int> _characters = [.. Enumerable.Range(' ', '~' - ' ' + 1)];
        private Font? _font;
        private int _fontHeight;

        /// <summary>
        /// Place of the window before it was in full screen, otherwise null
        /// </summary>
        private (Vector2 Position, int Width, int Height)? _windowed;
        private bool _hasPressedEscape;

        public DrawingWindow(WindowOptions options)
        {
            if (_isOpen)
                throw new RunException("There is already a window. Close it before opening another one.");
            _canvas = options.Canvas;
            try
            {
                Raylib.SetTraceLogLevel(TraceLogLevel.None);
                Raylib.SetConfigFlags(ConfigFlags.Msaa4xHint | ConfigFlags.VSyncHint | ConfigFlags.HighDpiWindow 
                    | ConfigFlags.ResizableWindow | ConfigFlags.HiddenWindow);
                Raylib.InitWindow(800, 600, options.Title);
            }
            catch (Exception e) when (e is DllNotFoundException or BadImageFormatException)
            {
                throw new RunException("There is no way to open a window on this system. To write a file instead, use 'svg'.");
            }
            if (!Raylib.IsWindowReady())
                throw new RunException("The window cannot be opened. To write a file instead, use 'svg'.");
            _isOpen = true;
            Raylib.SetExitKey(KeyboardKey.Null); // the Escape key also leaves the full screen
            PlaceWindow(options);
            Raylib.ClearWindowState(ConfigFlags.HiddenWindow);
            if (options.IsFullScreen)
                ToggleFullScreen();
            if (options.IsAnimated)
            {
                // the screen does not always make the program wait, for example when the window is hidden
                var rate = Raylib.GetMonitorRefreshRate(Raylib.GetCurrentMonitor());
                Raylib.SetTargetFPS(rate > 0 ? rate : 60);
            }
            else
                Raylib.EnableEventWaiting(); // nothing changes, so it is only drawn again when it is needed
        }

        public bool IsClosed => _hasPressedEscape || Raylib.WindowShouldClose();

        /// <summary>
        /// Gives its size to the window, in the middle of the workspace
        /// </summary>
        private static void PlaceWindow(WindowOptions options)
        {
            // the system counts in pixels, except macOS that already enlarges what is shown
            var unit = OperatingSystem.IsMacOS() ? 1 : FindScale();
            var workspace = FindWorkspace();
            var title = TitleHeight * unit;
            var height = workspace.Height - title;
            var size = options.FindWindowSize(new(workspace.Width / unit, height / unit));
            var (windowWidth, windowHeight) = (Math.Max(1, size.X * unit), Math.Max(1, size.Y * unit));
            Raylib.SetWindowSize((int)Math.Round(windowWidth), (int)Math.Round(windowHeight));
            Raylib.SetWindowPosition((int)(workspace.X + Math.Max(0, (workspace.Width - windowWidth) / 2)),
                (int)(workspace.Y + title + Math.Max(0, (height - windowHeight) / 2)));
        }

        /// <summary>
        /// Number of pixels for a unit of 1/96 inch
        /// </summary>
        private static double FindScale() => Raylib.GetWindowScaleDPI().Y is > 0 and var scale ? scale : 1;

        /// <summary>
        /// Part of the screen that is not used by the system, or the whole screen if it is not known
        /// </summary>
        private static (double X, double Y, double Width, double Height) FindWorkspace()
        {
            if (OperatingSystem.IsWindows())
            {
                var information = new MonitorInformation { Size = Marshal.SizeOf<MonitorInformation>() };
                if (GetMonitorInfoW(MonitorFromWindow(GetWindowHandle(), NearestMonitor), ref information))
                {
                    var area = information.Workspace;
                    return (area.Left, area.Top, area.Right - area.Left, area.Bottom - area.Top);
                }
            }
            var monitor = Raylib.GetCurrentMonitor();
            var position = Raylib.GetMonitorPosition(monitor);
            return (position.X, position.Y, Raylib.GetMonitorWidth(monitor), Raylib.GetMonitorHeight(monitor));
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct Area
        {
            public int Left, Top, Right, Bottom;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct MonitorInformation
        {
            public int Size;
            public Area Monitor;
            public Area Workspace;
            public int Flags;
        }

        private const int NearestMonitor = 2;

        [DllImport("user32.dll")]
        private static extern nint MonitorFromWindow(nint window, int choice);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool GetMonitorInfoW(nint monitor, ref MonitorInformation information);

        [DllImport(Raylib.NativeLibName, CallingConvention = CallingConvention.Cdecl)]
        private static extern nint GetWindowHandle();

        private void ToggleFullScreen()
        {
            if (_windowed is var (position, width, height))
            {
                Raylib.ToggleBorderlessWindowed();
                // Raylib does not give back the same size when the system enlarges what is shown
                Raylib.SetWindowSize(width, height);
                Raylib.SetWindowPosition((int)position.X, (int)position.Y);
                _windowed = null;
            }
            else
            {
                var unit = OperatingSystem.IsMacOS() ? FindScale() : 1;
                _windowed = (Raylib.GetWindowPosition(), (int)(Raylib.GetRenderWidth() / unit), (int)(Raylib.GetRenderHeight() / unit));
                Raylib.ToggleBorderlessWindowed();
            }
        }

        private static bool IsAltDown => Raylib.IsKeyDown(KeyboardKey.LeftAlt) || Raylib.IsKeyDown(KeyboardKey.RightAlt);

        /// <summary>
        /// F11 and Alt+Enter change to full screen or back. Escape goes back to the window, then closes it.
        /// </summary>
        private void HandleKeys()
        {
            if (Raylib.IsKeyPressed(KeyboardKey.F11) || IsAltDown && Raylib.IsKeyPressed(KeyboardKey.Enter)
                || _windowed != null && Raylib.IsKeyPressed(KeyboardKey.Escape))
                ToggleFullScreen();
            else if (Raylib.IsKeyPressed(KeyboardKey.Escape))
                _hasPressedEscape = true;
        }

        /// <summary>
        /// Size of the inside of the window. The one given by Raylib is not always up to date.
        /// </summary>
        private static Point FindArea()
        {
            var scale = Raylib.GetWindowScaleDPI();
            return new(Math.Max(1, Raylib.GetRenderWidth() / scale.X), Math.Max(1, Raylib.GetRenderHeight() / scale.Y));
        }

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

        public Point CanvasSize => _canvas.PlaceIn(FindArea()).Size;

        public WindowInput ReadInput()
        {
            List<KeyboardKey> pressed = [];
            for (var key = (KeyboardKey)Raylib.GetKeyPressed(); key != KeyboardKey.Null; key = (KeyboardKey)Raylib.GetKeyPressed())
                pressed.Add(key);
            var held = _allKeys.Where(k => Raylib.IsKeyDown(k));
            if (IsAltDown)
            {
                // Alt+Enter is not for the program
                pressed.Remove(KeyboardKey.Enter);
                held = held.Where(k => k != KeyboardKey.Enter);
            }
            var placement = _canvas.PlaceIn(FindArea());
            var mouse = Raylib.GetMousePosition();
            return new(ToKeys(held), ToKeys(pressed), placement.FromWindow(new(mouse.X, mouse.Y)),
                Raylib.IsMouseButtonPressed(MouseButton.Left), placement.Size);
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
            var area = FindArea();
            var placement = _canvas.PlaceIn(area);
            var font = FindFont(drawings, placement.Scale);
            Raylib.BeginDrawing();
            Raylib.ClearBackground(Color.White);
            foreach (var drawing in drawings)
                Draw(drawing, font, placement);
            DrawBands(area, placement.Offset);
            Raylib.EndDrawing();
            HandleKeys();
        }

        /// <summary>
        /// Hides what is outside of the canvas, on the sides or above and below
        /// </summary>
        private static void DrawBands(Point area, Point offset)
        {
            if (offset.X > 0)
                foreach (var x in new[] { 0, area.X - offset.X })
                    Raylib.DrawRectangleV(new((float)x, 0), new((float)offset.X, (float)area.Y), Color.Black);
            if (offset.Y > 0)
                foreach (var y in new[] { 0, area.Y - offset.Y })
                    Raylib.DrawRectangleV(new(0, (float)y), new((float)area.X, (float)offset.Y), Color.Black);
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
        /// Loads the characters that are used, as the font of Raylib only has the ones of English.
        /// They are loaded again when their size changes, to stay sharp.
        /// </summary>
        private Font FindFont(IReadOnlyList<Drawing> drawings, double scale)
        {
            var height = (int)Math.Clamp(Math.Round(LineHeight * scale * FindScale()), 4, 200);
            var count = _characters.Count;
            foreach (var text in drawings.OfType<TextDrawing>())
                foreach (var rune in text.Text.EnumerateRunes())
                    _characters.Add(rune.Value);
            if (_font is Font font && _characters.Count == count && _fontHeight == height)
                return font;
            if (_fonts.FirstOrDefault(File.Exists) is not string file)
                return Raylib.GetFontDefault();
            if (_font is Font previous)
                Raylib.UnloadFont(previous);
            int[] characters = [.. _characters];
            var loaded = Raylib.LoadFontEx(file, height, characters, characters.Length);
            Raylib.SetTextureFilter(loaded.Texture, TextureFilter.Bilinear);
            _font = loaded;
            _fontHeight = height;
            return loaded;
        }

        private static void Draw(Drawing drawing, Font font, CanvasPlacement placement)
        {
            var color = new Color(drawing.Color.Red, drawing.Color.Green, drawing.Color.Blue, (byte)255);
            var scale = placement.Scale;
            var position = ToVector(drawing.Position);
            switch (drawing)
            {
                case Circle circle:
                    var radius = (float)(Math.Abs(circle.Radius) * scale);
                    Raylib.DrawCircleSector(position, radius, 0, 360, (int)Math.Clamp(radius, 36, 360), color);
                    break;
                case Rectangle rectangle:
                    var end = ToVector(rectangle.Position + rectangle.Size);
                    Raylib.DrawRectangleV(Vector2.Min(position, end), Vector2.Abs(end - position), color);
                    break;
                case Line line:
                    Raylib.DrawLineEx(position, ToVector(line.End), (float)(Line.Thickness * scale), color);
                    break;
                case TextDrawing text:
                    Raylib.DrawTextEx(font, text.Text, position, (float)(LineHeight * scale), 0, color);
                    break;
                default:
                    throw new NotSupportedException(drawing.GetType().Name);
            }

            Vector2 ToVector(Point point)
            {
                var (x, y) = placement.ToWindow(point);
                return new((float)x, (float)y);
            }
        }
    }
}
