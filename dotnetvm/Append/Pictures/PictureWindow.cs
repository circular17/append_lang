using System.Numerics;
using Raylib_cs;

namespace Append.Pictures
{
    /// <summary>
    /// Shows pictures in a window, with the library Raylib
    /// </summary>
    internal static class PictureWindow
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
        private const double LineHeight = TextPicture.Size * 1.33;

        public static void Show(IReadOnlyList<Picture> pictures, Point size)
        {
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
            try
            {
                var font = LoadFont(pictures);
                Raylib.EnableEventWaiting(); // nothing changes, so it is only drawn again when it is needed
                while (!Raylib.WindowShouldClose())
                {
                    Raylib.BeginDrawing();
                    Raylib.ClearBackground(Color.White);
                    foreach (var picture in pictures)
                        Draw(picture, font);
                    Raylib.EndDrawing();
                }
            }
            finally
            {
                Raylib.CloseWindow();
            }
        }

        /// <summary>
        /// Loads the characters that are used, as the font of Raylib only has the ones of English
        /// </summary>
        private static Font LoadFont(IReadOnlyList<Picture> pictures)
        {
            int[] characters = [.. pictures.OfType<TextPicture>().SelectMany(t => t.Text.EnumerateRunes()).Select(r => r.Value).Distinct()];
            if (characters.Length == 0 || _fonts.FirstOrDefault(File.Exists) is not string file)
                return Raylib.GetFontDefault();
            var font = Raylib.LoadFontEx(file, (int)Math.Round(LineHeight * Raylib.GetWindowScaleDPI().Y), characters, characters.Length);
            Raylib.SetTextureFilter(font.Texture, TextureFilter.Bilinear);
            return font;
        }

        private static void Draw(Picture picture, Font font)
        {
            var color = new Color(picture.Color.Red, picture.Color.Green, picture.Color.Blue, (byte)255);
            var position = ToVector(picture.Position);
            switch (picture)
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
                case TextPicture text:
                    Raylib.DrawTextEx(font, text.Text, position, (float)LineHeight, 0, color);
                    break;
                default:
                    throw new NotSupportedException(picture.GetType().Name);
            }
        }

        private static Vector2 ToVector(Point point) => new((float)point.X, (float)point.Y);
    }
}
