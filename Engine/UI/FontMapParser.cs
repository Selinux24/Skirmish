using Engine.Mathematics;
using System;
using System.Collections.Generic;
using System.Text;

namespace Engine.UI
{
    /// <summary>
    /// Font map text parser
    /// </summary>
    public static class FontMapParser
    {
        #region Helper Structs & Classes

        /// <summary>
        /// Enumerates the lines of a text split by the environment new line, matching string split semantics
        /// </summary>
        /// <remarks>
        /// Constructor
        /// </remarks>
        /// <param name="text">Text to enumerate</param>
        /// <param name="newLine">Line separator</param>
        private ref struct LineEnumerator(string text, string newLine)
        {
            private readonly string text = text;
            private readonly string newLine = newLine;
            private int lineStart = 0;

            /// <summary>
            /// Current line content
            /// </summary>
            public ReadOnlySpan<char> Current { get; private set; }
            /// <summary>
            /// True when the current line is the last one
            /// </summary>
            public bool IsLast { get; private set; }

            /// <summary>
            /// Advances to the next line
            /// </summary>
            /// <returns>False when there are no more lines</returns>
            public bool MoveNext()
            {
                if (lineStart > text.Length)
                {
                    return false;
                }

                int end = lineStart;
                while (end < text.Length && !text.AsSpan(end).StartsWith(newLine.AsSpan()))
                {
                    end++;
                }

                Current = text.AsSpan(lineStart, end - lineStart);
                IsLast = end == text.Length;
                lineStart = IsLast ? text.Length + 1 : end + newLine.Length;
                return true;
            }
        }

        #endregion

        /// <summary>
        /// Parses a sentence
        /// </summary>
        /// <param name="text">Text to parse</param>
        /// <param name="defaultForeColor">Default fore color</param>
        /// <param name="defaultShadowColor">Default shadow color</param>
        /// <returns>Returns the parsed text struct</returns>
        public static FontMapParsedSentence ParseSentence(string text, Color4 defaultForeColor, Color4 defaultShadowColor)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                return FontMapParsedSentence.Empty;
            }

            string newLine = Environment.NewLine;

            //Count parts first so the result arrays are allocated once
            int partCount = 0;
            var lines = new LineEnumerator(text, newLine);
            while (lines.MoveNext())
            {
                if (lines.Current.IsEmpty)
                {
                    continue;
                }

                //Words plus the separators between them: 2 spaces + 1
                int spaces = 0;
                for (int i = 0; i < lines.Current.Length; i++)
                {
                    if (lines.Current[i] == ' ')
                    {
                        spaces++;
                    }
                }
                partCount += spaces * 2 + 1;
                if (!lines.IsLast)
                {
                    partCount++; //New line part
                }
            }

            var parts = new string[partCount];
            var colors = new Color4[partCount][];
            var shadowColors = new Color4[partCount][];
            var textBuilder = new StringBuilder(text.Length);
            var foreColors = new List<Color4>();
            var shadowColorList = new List<Color4>();
            var parsedLine = new StringBuilder();

            //Restart the line enumeration for the fill pass
            lines = new LineEnumerator(text, newLine);

            int index = 0;
            while (lines.MoveNext())
            {
                if (lines.Current.IsEmpty)
                {
                    continue;
                }

                ParseLine(lines.Current, defaultForeColor, defaultShadowColor, parsedLine, foreColors, shadowColorList);

                //Emit word parts; each word consumes its characters plus the separating space color
                int cursor = 0;
                int wordStart = 0;
                int length = parsedLine.Length;
                for (int i = 0; i <= length; i++)
                {
                    if (i < length && parsedLine[i] != ' ')
                    {
                        continue;
                    }

                    string word = parsedLine.ToString(wordStart, i - wordStart);
                    int consume = Math.Min(word.Length + 1, foreColors.Count - cursor);
                    var wordColors = new Color4[consume];
                    var wordShadowColors = new Color4[consume];
                    for (int c = 0; c < consume; c++)
                    {
                        wordColors[c] = foreColors[cursor + c];
                        wordShadowColors[c] = shadowColorList[cursor + c];
                    }
                    cursor += consume;

                    parts[index] = word;
                    colors[index] = wordColors;
                    shadowColors[index] = wordShadowColors;
                    textBuilder.Append(word);
                    index++;

                    if (i < length)
                    {
                        parts[index] = " ";
                        colors[index] = [Color4.Transparent];
                        shadowColors[index] = [Color4.Transparent];
                        textBuilder.Append(' ');
                        index++;
                    }

                    wordStart = i + 1;
                }

                if (!lines.IsLast)
                {
                    parts[index] = newLine;
                    colors[index] = [Color4.Transparent];
                    shadowColors[index] = [Color4.Transparent];
                    textBuilder.Append(newLine);
                    index++;
                }
            }

            return new()
            {
                Text = textBuilder.ToString(),
                Parts = parts,
                Colors = colors,
                ShadowColors = shadowColors,
            };
        }
        /// <summary>
        /// Parses a line into the parsed text and the per character colors
        /// </summary>
        /// <param name="line">Raw line content</param>
        /// <param name="defaultForeColor">Default fore color</param>
        /// <param name="defaultShadowColor">Default shadow color</param>
        /// <param name="parsedLine">Receives the line with the color codes removed</param>
        /// <param name="foreColors">Receives a fore color by character</param>
        /// <param name="shadowColors">Receives a shadow color by character</param>
        private static void ParseLine(ReadOnlySpan<char> line, Color4 defaultForeColor, Color4 defaultShadowColor, StringBuilder parsedLine, List<Color4> foreColors, List<Color4> shadowColors)
        {
            parsedLine.Clear();
            foreColors.Clear();
            shadowColors.Clear();

            Color4 currentFore = defaultForeColor;
            Color4 currentShadow = defaultShadowColor;

            int i = 0;
            while (i < line.Length)
            {
                if (line[i] == '#' && TryReadColorCode(line, i, out int codeEnd, out Color4 fore, out bool hasShadow, out Color4 shadow))
                {
                    //Adjacent color codes map to the same parsed character: last one wins
                    currentFore = fore;
                    if (hasShadow)
                    {
                        currentShadow = shadow;
                    }

                    i = codeEnd;

                    continue;
                }

                parsedLine.Append(line[i]);
                foreColors.Add(currentFore);
                shadowColors.Add(currentShadow);
                i++;
            }
        }
        /// <summary>
        /// Reads a fixed-length #AARRGGBB hex code, so a digit right after a code is never absorbed
        /// </summary>
        /// <param name="line">Line being parsed</param>
        /// <param name="start">Index of the leading '#'</param>
        /// <param name="end">Returns the index right after the consumed code</param>
        /// <param name="fore">Returns the fore color value</param>
        /// <param name="hasShadow">True when a "|#AARRGGBB" shadow code follows</param>
        /// <param name="shadow">Returns the shadow color value when present</param>
        /// <returns>True when a fore color code was read at start</returns>
        private static bool TryReadColorCode(ReadOnlySpan<char> line, int start, out int end, out Color4 fore, out bool hasShadow, out Color4 shadow)
        {
            fore = Color4.Transparent;
            shadow = Color4.Transparent;
            hasShadow = false;
            end = start;

            if (start + 9 > line.Length
                || !TryReadHexByte(line, start + 1, out byte a)
                || !TryReadHexByte(line, start + 3, out byte r)
                || !TryReadHexByte(line, start + 5, out byte g)
                || !TryReadHexByte(line, start + 7, out byte b))
            {
                return false;
            }

            fore = new(r / 255f, g / 255f, b / 255f, a / 255f);
            end = start + 9;

            //A shadow color may follow the fore color code after a "|"
            if (end + 10 <= line.Length && line[end] == '|' && line[end + 1] == '#'
                && TryReadHexByte(line, end + 2, out byte sa)
                && TryReadHexByte(line, end + 4, out byte sr)
                && TryReadHexByte(line, end + 6, out byte sg)
                && TryReadHexByte(line, end + 8, out byte sb))
            {
                shadow = new(sr / 255f, sg / 255f, sb / 255f, sa / 255f);
                hasShadow = true;
                end += 10;
            }

            return true;
        }
        /// <summary>
        /// Reads two hex digits as a byte
        /// </summary>
        /// <param name="line">Line being parsed</param>
        /// <param name="start">Index of the first digit</param>
        /// <param name="value">Returns the byte value</param>
        /// <returns>True when both characters are hex digits</returns>
        private static bool TryReadHexByte(ReadOnlySpan<char> line, int start, out byte value)
        {
            value = 0;

            if (start + 2 > line.Length)
            {
                return false;
            }

            int high = HexValue(line[start]);
            int low = HexValue(line[start + 1]);

            if (high < 0 || low < 0)
            {
                return false;
            }

            value = (byte)((high << 4) | low);
            return true;
        }
        /// <summary>
        /// Gets the numeric value of a hex digit
        /// </summary>
        /// <param name="c">Digit character</param>
        /// <returns>Returns the value, or -1 when not a hex digit</returns>
        private static int HexValue(char c) => c switch
        {
            >= '0' and <= '9' => c - '0',
            >= 'A' and <= 'F' => c - 'A' + 10,
            >= 'a' and <= 'f' => c - 'a' + 10,
            _ => -1
        };
    }
}
