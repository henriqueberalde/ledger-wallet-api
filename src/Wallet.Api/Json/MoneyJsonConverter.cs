using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Wallet.Api.Json;

public sealed class MoneyJsonConverter : JsonConverter<decimal>
{
    private const int FractionDigits = 4;
    private const string Format = "F4";

    public override decimal Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
        reader.GetDecimal();

    public override void Write(Utf8JsonWriter writer, decimal value, JsonSerializerOptions options)
    {
        if (decimal.Round(value, FractionDigits, MidpointRounding.AwayFromZero) != value)
        {
            throw new InvalidOperationException("A monetary value has more than four decimal places.");
        }

        writer.WriteRawValue(value.ToString(Format, CultureInfo.InvariantCulture));
    }
}
