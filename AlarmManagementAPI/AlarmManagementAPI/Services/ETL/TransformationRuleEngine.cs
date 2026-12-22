namespace AlarmManagementAPI.Services.ETL;

using global::AlarmManagementAPI.Dtos;
using System.Globalization;

public sealed class TransformationRuleEngine
{
    // Returned when a row should be skipped (e.g. no lookup mapping exists)
    public static readonly object SkipRow = new();

    public object? Apply(
        object? value,
        List<RuleDto> rules)
    {
        foreach (var rule in rules)
        {
            value = ApplyRule(value, rule);

            // Stop processing further rules if this row must be skipped
            if (ReferenceEquals(value, SkipRow))
                return SkipRow;
        }
        return value;
    }

    private static readonly TimeZoneInfo IstTimeZone = GetIstTimeZone();

    private static TimeZoneInfo GetIstTimeZone()
    {
        try
        {
            return TimeZoneInfo.FindSystemTimeZoneById("Asia/Kolkata");
        }
        catch (TimeZoneNotFoundException)
        {
            return TimeZoneInfo.FindSystemTimeZoneById("India Standard Time");
        }
    }

    private static object? ApplyRule(object? value, RuleDto rule)
    {
        var parameters = rule.Parameters;

        parameters.TryGetValue("value", out var defaultValue);

        switch (rule.Type)
        {
            case "Keep":
                return value;

            case "Trim":
                return value is string text ? text.Trim() : value;

            case "Uppercase":
                return value is string upper
                    ? upper.ToUpperInvariant()
                    : value;

            case "Lowercase":
                return value is string lower
                    ? lower.ToLowerInvariant()
                    : value;

            case "DefaultIfEmpty":
                return value is null ||
                       value == DBNull.Value ||
                       string.IsNullOrWhiteSpace(value.ToString())
                    ? defaultValue
                    : value;

            case "ConvertDateTime":
                if (value is null || value == DBNull.Value)
                    return null;

                if (value is DateTime dateTime)
                    return dateTime;

                if (DateTime.TryParse(
                    value.ToString(),
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.RoundtripKind,
                    out var parsed))
                    return parsed;

                throw new FormatException(
                    $"Cannot convert '{value}' to DateTime.");

            case "ConvertInt":
                if (value is null || value == DBNull.Value)
                    return null;

                return Convert.ToInt32(
                    value, CultureInfo.InvariantCulture);

            case "ConvertBoolean":
                if (value is null || value == DBNull.Value)
                    return null;

                if (value is bool boolean)
                    return boolean;

                var textValue = value.ToString()?.Trim();

                if (textValue is "1" ||
                    string.Equals(textValue, "true",
                        StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(textValue, "yes",
                        StringComparison.OrdinalIgnoreCase))
                    return true;

                if (textValue is "0" ||
                    string.Equals(textValue, "false",
                        StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(textValue, "no",
                        StringComparison.OrdinalIgnoreCase))
                    return false;

                throw new FormatException(
                    $"Cannot convert '{value}' to Boolean.");

            case "Lookup":
                var lookupKey = value?.ToString()?.Trim() ?? "";

                if (!parameters.TryGetValue(lookupKey, out var mapped))
                {
                    // No mapping found -> skip this row instead of throwing
                    return SkipRow;
                }

                parameters.TryGetValue("DataType", out var dataType);

                return ConvertValue(mapped, dataType?.ToString());

            case "Concat":
                parameters.TryGetValue("suffix", out var suffix);
                return $"{value}{suffix}";

            case "GMTtoIST":
                if (value is null || value == DBNull.Value)
                    return null;

                DateTime gmtTime;

                if (value is DateTime dt)
                {
                    gmtTime = dt;
                }
                else if (!DateTime.TryParse(
                             value.ToString(),
                             CultureInfo.InvariantCulture,
                             DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal,
                             out gmtTime))
                {
                    throw new FormatException(
                        $"Cannot convert '{value}' to DateTime for GMTtoIST.");
                }

                // Treat the input as UTC/GMT regardless of its Kind
                gmtTime = DateTime.SpecifyKind(gmtTime, DateTimeKind.Utc);

                return TimeZoneInfo.ConvertTimeFromUtc(gmtTime, IstTimeZone);

            case "FILETIMEtoIST":
                if (value is null || value == DBNull.Value)
                    return null;

                long fileTime;

                if (value is long l)
                {
                    fileTime = l;
                }
                else if (!long.TryParse(
                             value.ToString(),
                             CultureInfo.InvariantCulture,
                             out fileTime))
                {
                    throw new FormatException(
                        $"Cannot convert '{value}' to FILETIME.");
                }

                DateTime utcTime;

                try
                {
                    utcTime = DateTime.FromFileTimeUtc(fileTime);
                }
                catch (ArgumentOutOfRangeException)
                {
                    throw new FormatException(
                        $"Invalid FILETIME value '{value}'.");
                }

                return TimeZoneInfo.ConvertTimeFromUtc(
                    utcTime,
                    IstTimeZone);

            default:
                throw new NotSupportedException(
                    $"Transformation rule '{rule.Type}' is not supported.");
        }
    }

    private static object? ConvertValue(
        object? value,
        string? dataType)
    {
        if (value == null || value == DBNull.Value)
            return null;

        switch (dataType?.Trim().ToLowerInvariant())
        {
            case "string":
                return value.ToString();

            case "boolean":
            case "bool":
                if (value is bool b)
                    return b;

                var text = value.ToString()?.Trim();

                if (text is "1" ||
                    string.Equals(text, "true", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(text, "yes", StringComparison.OrdinalIgnoreCase))
                    return true;

                if (text is "0" ||
                    string.Equals(text, "false", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(text, "no", StringComparison.OrdinalIgnoreCase))
                    return false;

                throw new FormatException(
                    $"Cannot convert '{value}' to Boolean.");

            case "int":
            case "integer":
                return Convert.ToInt32(
                    value,
                    CultureInfo.InvariantCulture);

            case "long":
            case "bigint":
                return Convert.ToInt64(
                    value,
                    CultureInfo.InvariantCulture);

            case "decimal":
                return Convert.ToDecimal(
                    value,
                    CultureInfo.InvariantCulture);

            case "double":
                return Convert.ToDouble(
                    value,
                    CultureInfo.InvariantCulture);

            case "datetime":
                return Convert.ToDateTime(
                    value,
                    CultureInfo.InvariantCulture);

            case "guid":
                return Guid.Parse(value.ToString()!);

            case null:
            case "":
            case "object":
                return value;

            default:
                throw new NotSupportedException(
                    $"Data type '{dataType}' is not supported.");
        }
    }
}