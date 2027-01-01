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
