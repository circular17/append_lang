using System.Text;

namespace Append.Types
{
    /// <summary>
    /// Reading and writing files. The texts are in UTF-8. The problems that can happen are errors of the language.
    /// </summary>
    internal static class TextFile
    {
        // an invalid character is an error, rather than being silently replaced
        private static readonly UTF8Encoding _encoding = new(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);

        public static Value ReadLines(Value path, OutcomeTypeDef result, TypeId type)
            => Try(path, "read", result, type, p => Value.FromObject(
                new ListValue(Array.ConvertAll(File.ReadAllLines(p, _encoding), Value.FromString)), result.ValueType));

        public static Value WriteLines(Value lines, Value path, OutcomeTypeDef result, TypeId type)
            => Try(path, "written", result, type, p =>
            {
                File.WriteAllLines(p, ListValue.Of(lines).Items.Select(StringTypeDef.GetValue), _encoding);
                return Value.Void;
            });

        public static Value ReadText(Value path, OutcomeTypeDef result, TypeId type)
            => Try(path, "read", result, type, p => Value.FromString(File.ReadAllText(p, _encoding)));

        public static Value WriteText(Value text, Value path, OutcomeTypeDef result, TypeId type)
            => Try(path, "written", result, type, p => Write(p, StringTypeDef.GetValue(text)));

        public static Value ReadBytes(Value path, OutcomeTypeDef result, TypeId type)
            => Try(path, "read", result, type, p => BytesValue.ToValue(File.ReadAllBytes(p)));

        public static Value WriteBytes(Value bytes, Value path, OutcomeTypeDef result, TypeId type)
            => Try(path, "written", result, type, p =>
            {
                using var file = new FileStream(p, FileMode.Create, FileAccess.Write);
                file.Write(BytesValue.Of(bytes).Content.Span);
                return Value.Void;
            });

        /// <summary>
        /// Path made of several parts, with the separator of the system. A full path replaces the parts before it.
        /// </summary>
        public static Value CombinePath(Value parts)
            => Value.FromString(Path.Combine([.. ListValue.Of(parts).Items.Select(StringTypeDef.GetValue)]));

        /// <summary>
        /// Path in a folder, given by someone who must not reach other files, or nothing if it goes outside. The file may not exist.
        /// </summary>
        /// <exception cref="RunException">The folder does not exist</exception>
        public static string? FindInside(string folder, string[] parts)
        {
            if (!Directory.Exists(folder))
                throw new RunException($"There is no folder '{folder}'.");
            if (!parts.All(IsPlainName))
                return null;
            var path = Path.Combine([folder, .. parts]);
            try
            {
                var root = Path.TrimEndingDirectorySeparator(Resolve(folder));
                var target = Path.TrimEndingDirectorySeparator(Resolve(path));
                var comparison = OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
                return target.Equals(root, comparison) || target.StartsWith(Path.EndsInDirectorySeparator(root) ? root : root + Path.DirectorySeparatorChar, comparison) 
                    ? path : null;
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
            {
                return null;
            }
        }

        /// <summary>
        /// Whether it is the name of a file or a folder, the same on all systems: not a path, a drive or a stream.
        /// Windows ignores a dot or a space at the end, and "SECRET~1" can be another name of a file.
        /// </summary>
        private static bool IsPlainName(string name)
            => name != "" && !name.Any(c => c is '/' or '\\' or ':' || char.IsControl(c)) && name[^1] is not ('.' or ' ')
                && !name.Zip(name.Skip(1)).Any(pair => pair.First == '~' && char.IsAsciiDigit(pair.Second));

        /// <summary>
        /// Full path once the links are followed, including the ones to folders
        /// </summary>
        private static string Resolve(string path, int linkCount = 0)
        {
            if (linkCount > 40)
                throw new IOException("There are too many links.");
            var full = Path.GetFullPath(path);
            var current = Path.GetPathRoot(full)!;
            var names = full[current.Length..].Split(Path.DirectorySeparatorChar, StringSplitOptions.RemoveEmptyEntries);
            for (int i = 0; i < names.Length; i++)
            {
                var next = Path.Combine(current, names[i]);
                FileSystemInfo info = Directory.Exists(next) ? new DirectoryInfo(next) : new FileInfo(next);
                if (info.LinkTarget != null && info.ResolveLinkTarget(returnFinalTarget: false) is { } target)
                    return Resolve(Path.Combine([target.FullName, .. names[(i + 1)..]]), linkCount + 1);
                current = next;
            }
            return current;
        }

        private static Value Write(string path, string text)
        {
            File.WriteAllText(path, text, _encoding);
            return Value.Void;
        }

        private static Value Try(Value path, string action, OutcomeTypeDef result, TypeId type, Func<string, Value> operation)
        {
            var name = StringTypeDef.GetValue(path);
            string message;
            try
            {
                var value = operation(name);
                return result.ValueType == TypeId.Void ? Value.FromObject(new TagValue(result.Ok, Value.Void), type) : value;
            }
            catch (FileNotFoundException)
            {
                message = $"There is no file '{name}'.";
            }
            catch (DirectoryNotFoundException)
            {
                message = $"The folder of '{name}' does not exist.";
            }
            catch (UnauthorizedAccessException)
            {
                message = Directory.Exists(name) ? $"'{name}' is a folder." : $"The file '{name}' cannot be {action}: access is denied.";
            }
            catch (DecoderFallbackException)
            {
                message = $"The file '{name}' is not a text in UTF-8.";
            }
            catch (EncoderFallbackException)
            {
                message = $"The text to write in '{name}' contains invalid characters.";
            }
            catch (Exception e) when (e is IOException or ArgumentException or NotSupportedException)
            {
                message = name == "" ? "The name of the file is empty." : $"The file '{name}' cannot be {action}: {e.Message}";
            }
            return Value.FromObject(new TagValue(result.Missing, Value.FromString(message)), type);
        }
    }
}
