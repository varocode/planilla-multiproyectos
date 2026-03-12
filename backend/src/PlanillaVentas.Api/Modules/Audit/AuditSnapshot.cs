using System;
using System.Globalization;
using System.Text;

namespace PlanillaVentas.Api.Modules.Audit;

public static class AuditSnapshot
{
    public static string FromPairs(params (string Key, object? Value)[] fields)
    {
        var builder = new StringBuilder();

        for (var i = 0; i < fields.Length; i++)
        {
            var (key, value) = fields[i];
            if (i > 0)
            {
                builder.Append('|');
            }

            builder.Append(key);
            builder.Append('=');
            builder.Append(FormatValue(value));
        }

        return builder.ToString();
    }

    private static string FormatValue(object? value)
    {
        return value switch
        {
            null => "*",
            DateOnly dateOnly => dateOnly.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            DateTimeOffset dateTimeOffset => dateTimeOffset.ToString("O", CultureInfo.InvariantCulture),
            bool boolValue => boolValue ? "true" : "false",
            _ => Convert.ToString(value, CultureInfo.InvariantCulture) ?? "*"
        };
    }
}
