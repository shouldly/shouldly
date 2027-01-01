using System.Globalization;
using Shouldly.Equivalency;
using Shouldly.Internals;

namespace Shouldly;

static class StringHelpers
{
    // The collections and unions whose contents are being formatted, outermost first, on this thread.
    [ThreadStatic]
    private static List<object>? _collectionsBeingFormatted;

    // Shared item budget across nested collections within a single formatted value.
    [ThreadStatic]
    private static bool _hasItemBudget;

    [ThreadStatic]
    private static int _remainingItems;

    private static bool IsBeingFormatted(object collection)
    {
        if (_collectionsBeingFormatted is null)
            return false;

        foreach (var outer in _collectionsBeingFormatted)
        {
            if (ReferenceEquals(outer, collection))
                return true;
        }

        return false;
    }

    internal static string? ToStringAwesomely(this object? value)
    {
        if (NullEquivalence.IsNull(value))
            return "null";

        if (Unions.TryGetContents(value, out var contents))
            return FormatUnion(value, contents);

        if (value is string text)
            return QuoteAndEscapeControlCharacters(text);

        if (value is char character)
            return char.IsControl(character) ? character.ToSafeString() : character.ToString();

        if (Numbers.IsNumber(value))
            return NumberAsInCSharp(value);

        var objectType = value.GetType();

        // A JsonObject would otherwise read as a dictionary and a JsonArray as a list, and lose their JSON.
        if (JsonValues.TextOf(CapturedSequence.Original(value)) is { } json)
            return ShortenText(json);

        // A Newtonsoft JToken enumerates its children and would otherwise read as nested empty brackets.
        if (NewtonsoftJson.TextOf(CapturedSequence.Original(value)) is { } newtonsoftJson)
            return ShortenText(newtonsoftJson);

        // An XmlNode would otherwise read as a list of its child nodes, without a name or a value.
        if (XmlValues.TextOf(CapturedSequence.Original(value)) is { } xml)
            return xml;

        if (value.TryGetEnumerable(out var enumerable))
            return FormatSequence(value, DictionaryEntries.Of(enumerable));

        if (value is Enum @enum)
            return @enum.ToStringAwesomely();

        if (value is DateTime dateTime)
            return dateTime.ToStringAwesomely();

        if (value is DateTimeOffset dateTimeOffset)
            return dateTimeOffset.ToStringAwesomely();

#if NET8_0_OR_GREATER
        if (value is DateOnly dateOnly)
            return dateOnly.ToStringAwesomely();

        if (value is TimeOnly timeOnly)
            return timeOnly.ToStringAwesomely();
#endif

        if (value is ConstantExpression constantExpression)
            return constantExpression.Value.ToStringAwesomely();

        if (value is MemberExpression { Expression: ConstantExpression constant, Member: FieldInfo info })
        {
            return info.GetValue(constant.Value).ToStringAwesomely();
        }

        if (value is BinaryExpression binaryExpression)
        {
            return ExpressionToString.ExpressionStringBuilder.ToString(binaryExpression);
        }

        if (value is DictionaryEntry entry)
        {
            return $"[{entry.Key.ToStringAwesomely()} => {entry.Value.ToStringAwesomely()}]";
        }

        if (objectType.IsGenericType && objectType.GetGenericTypeDefinition() == typeof(KeyValuePair<,>))
        {
            return FormatKeyValuePair(objectType, value);
        }

        var toString = value.ToStringInvariant();
        if (toString == objectType.FullName)
            return WithHashCode(toString, value);

        return toString; // ToString() may return null.
    }

    /// <summary>
    /// The text of a value compared with <paramref name="other"/>. When both are sequences, it holds the items that were
    /// compared, which needn't be those <see cref="ToStringAwesomely(object?)"/> shows: a collection can enumerate more
    /// than one kind of item, and a dictionary is only compared by its entries with another (issue #1537).
    /// </summary>
    /// <param name="value">The value to format.</param>
    /// <param name="other">The value it was compared with.</param>
    /// <param name="equality">How the assertion compared them, or null when that isn't known.</param>
    internal static string? ToStringAsCompared(this object? value, object? other, Equality? equality)
    {
        value = Unions.Unwrap(value);
        other = Unions.Unwrap(other);

        if (NullEquivalence.IsNull(value) || !EqualityStep.CanBeWalkedAgainst(value, other))
            return value.ToStringAwesomely();

        // JSON and XML read as their text, not as the items they hold.
        var original = CapturedSequence.Original(value);
        if (JsonValues.IsJson(original) || NewtonsoftJson.IsToken(original) || XmlValues.IsXml(original))
            return value.ToStringAwesomely();

        return (equality ?? Equality<object?>.Default).ItemsOf(value, other) is { } items
            ? FormatSequence(value, items)
            : value.ToStringAwesomely();
    }

    private static string? FormatUnion(object value, object? contents)
    {
        // A union that is a class can hold itself.
        var original = CapturedSequence.Original(value);
        if (original is ValueType)
            return contents.ToStringAwesomely();

        if (IsBeingFormatted(original))
            return EnumerableTruncationMarker;

        (_collectionsBeingFormatted ??= []).Add(original);
        try
        {
            return contents.ToStringAwesomely();
        }
        finally
        {
            _collectionsBeingFormatted.RemoveAt(_collectionsBeingFormatted.Count - 1);
        }
    }

    private static string FormatSequence(object value, IEnumerable items)
    {
        // A collection that holds itself, such as a Hashtable stored as one of its own values, would otherwise
        // be formatted again inside itself until the stack overflows.
        var original = CapturedSequence.Original(value);
        if (IsBeingFormatted(original))
            return "[" + EnumerableTruncationMarker + "]";

        string inspect;
        (_collectionsBeingFormatted ??= []).Add(original);
        try
        {
            inspect = "[" + string.Join(", ", FormatItemsCapped(items)) + "]";
        }
        finally
        {
            _collectionsBeingFormatted.RemoveAt(_collectionsBeingFormatted.Count - 1);
        }

        if (inspect == "[]")
        {
            // An empty query string or set of headers writes itself as nothing, or as a blank line.
            var text = original.ToString();
            if (text != original.GetType().FullName && !string.IsNullOrWhiteSpace(text))
                inspect += " (" + text + ")";
        }

        return inspect;
    }

    // A number reads as it would in source code, whatever the culture: "1,5d" is no literal, is hard to read in a list,
    // and doesn't match the source text of an actual value written as 1.5d. A type C# has no suffix for gets none.
    private static string? NumberAsInCSharp(object number) =>
        number switch
        {
            double.NaN => "double.NaN",
            double.PositiveInfinity => "double.PositiveInfinity",
            double.NegativeInfinity => "double.NegativeInfinity",
            float.NaN => "float.NaN",
            float.PositiveInfinity => "float.PositiveInfinity",
            float.NegativeInfinity => "float.NegativeInfinity",
#if NET5_0_OR_GREATER
            Half half when Half.IsNaN(half) => "Half.NaN",
            Half half when Half.IsPositiveInfinity(half) => "Half.PositiveInfinity",
            Half half when Half.IsNegativeInfinity(half) => "Half.NegativeInfinity",
#endif
            decimal => number.ToStringInvariant() + "m",
            double => number.ToStringInvariant() + "d",
            float => number.ToStringInvariant() + "f",
            long => number.ToStringInvariant() + "L",
            uint => number.ToStringInvariant() + "u",
            ulong => number.ToStringInvariant() + "uL",
            _ => number.ToStringInvariant()
        };

    /// <summary>
    /// The value's own text, in the invariant culture when its type ships with .NET. How any other type reads in the
    /// current culture is for that type to say.
    /// </summary>
    internal static string? ToStringInvariant(this object value) =>
        value is IFormattable formattable && FrameworkTypes.ShipsWithDotNet(value.GetType())
            ? formattable.ToString(null, CultureInfo.InvariantCulture)
            : value.ToString();

    /// <summary>
    /// The text <see cref="ToStringAwesomely(object?)"/> gives a value, without what it adds only to tell the value
    /// apart from others: the suffix of a numeric type, or the hash code of an object with no text of its own.
    /// </summary>
    internal static string? ToStringUndecorated(this object? value)
    {
        if (Numbers.IsNumber(value))
            return value.ToStringInvariant();

        var text = value.ToStringAwesomely();
        if (NullEquivalence.IsNull(value))
            return text;

        var typeName = value.GetType().FullName;
        return typeName is not null && text == WithHashCode(typeName, value) ? typeName : text;
    }

    // The hash code tells apart objects that don't override ToString. When GetHashCode throws, the type name has to
    // do: the exception would otherwise replace the assertion's own failure.
    private static string? WithHashCode(string? typeName, object value)
    {
        try
        {
            return $"{typeName} ({value.GetHashCode().ToString("D6", CultureInfo.InvariantCulture)})";
        }
        catch (Exception)
        {
            return typeName;
        }
    }

    [UnconditionalSuppressMessage("Trimming", "IL2070",
        Justification = "KeyValuePair<TKey, TValue> is a BCL type whose Key and Value properties define its public contract and are preserved by the trimmer.")]
    private static string FormatKeyValuePair(Type keyValuePairType, object value)
    {
        var key = keyValuePairType.GetProperty("Key")!.GetValue(value, null);
        var v = keyValuePairType.GetProperty("Value")!.GetValue(value, null);
        return $"[{key.ToStringAwesomely()} => {v.ToStringAwesomely()}]";
    }

    internal static string PascalToSpaced(this string pascal)
    {
        return Regex.Replace(pascal, "([A-Z])", match => " " + match.Value.ToLowerInvariant()).Trim();
    }

    internal static string Quotify(this string input) =>
        input.Replace('\'', '"');

    internal static string StripWhitespace(this string input) =>
        Regex.Replace(input, @"[\r\n\t\s]", "");

    internal static string CollapseWhitespace(this string input) =>
        Regex.Replace(input, @"[\r\n\t\s]+", " ");

    internal static string StripLambdaExpressionSyntax(this string input) =>
        Regex.Replace(input, @"^\(*\s*\)*\s*=>\s*", "");

    internal static string RemoveVariableAssignment(this string input)
    {
        var collapseWhitespace = Regex.Replace(input, @"^\w*\s+\w*\s*=[^>]\s*", "");
        collapseWhitespace = Regex.Replace(collapseWhitespace, @"\(\)\s*=\>\s*", "");
        return collapseWhitespace;
    }

    // Strips a single outer `{ ... }` or `( ... )` block, but only when the
    // brackets genuinely wrap the whole expression. A naive regex would greedily
    // match the first opening and last closing bracket even when they aren't a
    // pair (e.g. `((dynamic)new Foo()).NoExceptionMethod()` would lose its real
    // outer parens), so we balance the brackets to confirm the match.
    internal static string RemoveBlock(this string input)
    {
        var trimmed = input.Trim();
        if (trimmed.Length < 2)
            return input;

        var open = trimmed[0];
        var close = open switch
        {
            '{' => '}',
            '(' => ')',
            _ => '\0'
        };

        if (close == '\0' || trimmed[^1] != close)
            return input;

        var depth = 0;
        for (var i = 0; i < trimmed.Length; i++)
        {
            if (trimmed[i] == open)
            {
                depth++;
            }
            else if (trimmed[i] == close)
            {
                depth--;
                if (depth == 0)
                {
                    // The opening bracket only wraps the whole expression when
                    // its match is the final character; otherwise leave as-is.
                    return i == trimmed.Length - 1
                        ? trimmed[1..^1].Trim()
                        : input;
                }
            }
        }

        return input;
    }

    // Normalizes a CallerArgumentExpression-captured delegate expression (Action/Func)
    // so failure messages render the inner body the same way the legacy stack-trace
    // parser did: strip the `() =>` lambda prefix, collapse multi-line whitespace,
    // strip a single outer `{ ... }` block, and trim.
    internal static string? NormalizeDelegateExpression(this string? input) =>
        input is null
            ? null
            : input.StripLambdaExpressionSyntax().CollapseWhitespace().RemoveBlock().Trim();

    internal static string Clip(this string stringToClip, int maximumStringLength)
    {
        if (stringToClip.Length > maximumStringLength)
        {
            stringToClip = stringToClip[..maximumStringLength];
        }

        return stringToClip;
    }

    internal static string Clip(this string stringToClip, int maximumStringLength, string ellipsis)
    {
        if (stringToClip.Length > maximumStringLength)
        {
            stringToClip = stringToClip[..maximumStringLength] + ellipsis;
        }

        return stringToClip;
    }

    internal static string ToSafeString(this char c, EscapeStyle? escapeStyleOverride = null)
    {
        if (char.IsControl(c) || (char.IsWhiteSpace(c) && c != ' '))
        {
            var escapeStyle = escapeStyleOverride ?? ShouldlyConfiguration.EscapeStyle;
            if (escapeStyle == EscapeStyle.ControlPictures)
            {
                // Unicode control pictures (U+2400 block)
                return c switch
                {
                    '\0' => "\u2400", // ␀ NUL
                    '\a' => "\u2407", // ␇ BEL
                    '\t' => "\u2409", // ␉ HT
                    '\n' => "\u240A", // ␊ LF
                    '\v' => "\u240B", // ␋ VT
                    '\f' => "\u240C", // ␌ FF
                    '\r' => "\u240D", // ␍ CR
                    '\u007F' => "\u2421", // ␡ DEL
                    _ when c <= 0x26 => ((char)(0x2400 + c)).ToString(), // Other control chars
                    _ => $"\\u{(int)c:X4}"
                };
            }

            if (escapeStyle == EscapeStyle.Descriptive)
            {
                return c switch
                {
                    '\0' => "<NUL>",
                    '\a' => "<BEL>",
                    '\t' => "<TAB>",
                    '\n' => "<LF>",
                    '\v' => "<VT>",
                    '\f' => "<FF>",
                    '\r' => "<CR>",
                    '\u007F' => "<DEL>",
                    _ => $"<U+{(int)c:X4}>"
                };
            }

            switch (c)
            {
                case '\r':
                    return @"\r";
                case '\n':
                    return @"\n";
                case '\t':
                    return @"\t";
                case '\a':
                    return @"\a";
                case '\v':
                    return @"\v";
                case '\f':
                    return @"\f";
                case '\0':
                    return @"\0";
                default:
                    return $"\\u{(int)c:X4}";
            }
        }

        return c.ToString();
    }

    internal static bool NeedsEscaping(this char c) =>
        char.IsControl(c) || (char.IsWhiteSpace(c) && c != ' ');

    // Use the same fallback as the character diff when "\r" is also literal text.
    internal static string WithVisibleCarriageReturns(this string text) =>
        text.Replace("\r", '\r'.ToSafeString(FallbackEscapeStyle));

    // The style for text that looks the same as an escaped character in the C# style.
    private static EscapeStyle FallbackEscapeStyle =>
        ShouldlyConfiguration.DiffStyle == DiffStyle.Ascii ? EscapeStyle.Descriptive : EscapeStyle.ControlPictures;

    // Shows a character differently from how the current style shows it.
    private static string ToFallbackString(char c)
    {
        if (c.ToSafeString()[0] != '\\')
            return c.ToSafeString(EscapeStyle.CStyle);

        // Some characters, such as U+00A0, have no control picture and would get the C# escape again.
        var shown = c.ToSafeString(FallbackEscapeStyle);
        return shown[0] == '\\' ? c.ToSafeString(EscapeStyle.Descriptive) : shown;
    }

    internal static string EscapeCharacters(this string text, bool useFallback = false)
    {
        if (!text.Any(c => c.NeedsEscaping()))
            return text;

        var sb = new StringBuilder(text.Length + 8);
        foreach (var c in text)
        {
            if (c.NeedsEscaping())
                sb.Append(useFallback ? ToFallbackString(c) : c.ToSafeString());
            else
                sb.Append(c);
        }

        return sb.ToString();
    }

    // Failure messages print strings on the "should be" / "but was" lines. A raw control
    // character there can recolour the terminal or move its cursor, so those characters
    // are shown with the same escapes as the difference display. A line feed is kept as a
    // line break, so that multi-line text stays readable.
    private static string QuoteAndEscapeControlCharacters(string value) =>
        "\"" + EscapeControlCharacters(value, keepCarriageReturnInLineBreaks: false) + "\"";

    // The message of an exception is rarely compared with anything, so a CRLF in it is only a line break. When two
    // different messages would read the same, useFallback shows every control character, that one included, another way.
    internal static string? EscapeControlCharactersInExceptionMessage(this string? message, bool useFallback = false) =>
        message == null ? null : EscapeControlCharacters(message, keepCarriageReturnInLineBreaks: !useFallback, useFallback);

    private static string EscapeControlCharacters(
        string value, bool keepCarriageReturnInLineBreaks, bool useFallback = false)
    {
        var sb = new StringBuilder(value.Length);
        for (var i = 0; i < value.Length; i++)
        {
            var c = value[i];
            var isLineBreak = c == '\n'
                || (keepCarriageReturnInLineBreaks && c == '\r' && i + 1 < value.Length && value[i + 1] == '\n');

            if (char.IsControl(c) && !isLineBreak)
                sb.Append(useFallback ? ToFallbackString(c) : c.ToSafeString());
            else
                sb.Append(c);
        }

        return sb.ToString();
    }

    [return: NotNullIfNotNull(nameof(s))]
    internal static string? NormalizeLineEndings(this string? s) =>
        s == null ? null : Regex.Replace(s, @"\r\n?", "\n");

    /// <summary>
    /// Ends every line of a failure message in <see cref="Environment.NewLine"/>, which test runners split messages
    /// on. A message is put together from parts that may each use another line ending: raw string literals have that
    /// of the source file they were compiled from, and text from the caller has its own.
    /// </summary>
    internal static string UsePlatformLineEndings(this string message) =>
        message.NormalizeLineEndings().Replace("\n", Environment.NewLine);

    /// <summary>
    /// Formats a sequence as <c>[a, b, ...]</c> like <see cref="ToStringAwesomely(object?)"/>, but
    /// appends the <c>...</c> marker whenever <paramref name="moreMayFollow"/> is set, for an item
    /// list drawn from a sequence that was only partly read.
    /// </summary>
    internal static string ToStringAwesomely(this IEnumerable items, bool moreMayFollow) =>
        "[" + string.Join(", ", FormatItemsCapped(items, moreMayFollow)) + "]";

    /// <summary>
    /// Shortens long text (such as JSON) to <see cref="ShouldlyConfiguration.MaxStringLengthInMessages"/> characters,
    /// matching how long strings are shortened in failure messages.
    /// </summary>
    internal static string ShortenText(string text)
    {
        var limit = ShouldlyConfiguration.MaxStringLengthInMessages;
        return text.Length <= limit
            ? text
            : $"{text[..limit]} (truncated to {limit} of {text.Length} characters, see {nameof(ShouldlyConfiguration)}.{nameof(ShouldlyConfiguration.MaxStringLengthInMessages)})";
    }

    internal static ItemBudgetScope BeginItemBudget() => new();

    internal static bool TryConsumeItem()
    {
        if (_remainingItems == 0)
            return false;

        _remainingItems--;
        return true;
    }

    internal readonly struct ItemBudgetScope : IDisposable
    {
        private readonly bool _ownsBudget;

        public ItemBudgetScope()
        {
            _ownsBudget = !_hasItemBudget;
            if (_ownsBudget)
            {
                _hasItemBudget = true;
                _remainingItems = ShouldlyConfiguration.MaxEnumerableItemsInMessages;
            }
        }

        public void Dispose()
        {
            if (_ownsBudget)
                _hasItemBudget = false;
        }
    }

    // Formats at most MaxEnumerableItemsInMessages items across the whole value (all nesting levels combined),
    // reading only one more to learn whether to append the "..." marker, so infinite, huge, or deeply nested
    // sequences can't hang or blow up the message.
    private static List<string?> FormatItemsCapped(IEnumerable enumerable, bool moreMayFollow = false)
    {
        using var _ = BeginItemBudget();
        var items = new List<string?>();
        var truncated = false;

        foreach (var item in enumerable)
        {
            if (!TryConsumeItem())
            {
                truncated = true;
                break;
            }

            items.Add(item.ToStringAwesomely());
        }

        if (truncated || moreMayFollow)
            items.Add(EnumerableTruncationMarker);

        return items;
    }

    internal const string EnumerableTruncationMarker = "...";

    private static string ToStringAwesomely(this Enum value) =>
        value.GetType().Name + "." + value;

    private static string ToStringAwesomely(this DateTime value) =>
        value.ToString("o");

    private static string ToStringAwesomely(this DateTimeOffset value) =>
        value.ToString("o");

#if NET8_0_OR_GREATER
    private static string ToStringAwesomely(this DateOnly value) =>
        value.ToString("O");

    private static string ToStringAwesomely(this TimeOnly value) =>
        value.ToString("O");
#endif
}