using System.Collections.Generic;
using System.Text;

namespace MakeItOffline.Cli;

/// <summary>
/// Splits a typed line into words.
/// </summary>
public static class CommandLine
{
    /// <summary>
    /// Words are separated by spaces. Quotes keep words together, "" is a quote inside quotes, and # starts a comment.
    /// </summary>
    public static string[] Split(string line)
    {
        var words = new List<string>();
        var word = new StringBuilder();
        var isQuoted = false;
        var hasWord = false;

        for (var i = 0; i < line.Length; i++)
        {
            var c = line[i];

            if (isQuoted)
            {
                if (c != '"')
                {
                    word.Append(c);
                }
                else if (i + 1 < line.Length && line[i + 1] == '"')
                {
                    word.Append('"');
                    i++;
                }
                else
                {
                    isQuoted = false;
                }
            }
            else if (c == '"')
            {
                isQuoted = true;
                hasWord = true;
            }
            else if (c is ' ' or '\t')
            {
                if (hasWord)
                {
                    words.Add(word.ToString());
                    word.Clear();
                    hasWord = false;
                }
            }
            else if (c == '#' && words.Count == 0 && !hasWord)
            {
                // Only a whole line is a comment, because selectors contain #
                return [];
            }
            else
            {
                word.Append(c);
                hasWord = true;
            }
        }

        if (hasWord)
        {
            words.Add(word.ToString());
        }

        return words.ToArray();
    }
}
