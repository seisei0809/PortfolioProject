using System.Text.Json;
using System.Text.Json.Serialization;

namespace Seisei3DActionGame.Framework;

/// <summary>
/// LayerMaskを、数値・名前1つ・名前の配列のどれからでも読み、数値で書く。
/// </summary>
internal sealed class LayerMaskJsonConverter : JsonConverter<LayerMask> {

    /// <summary>
    /// 数値・名前・名前の配列からLayerMaskを読む。
    /// </summary>
    /// <param name="reader">JSONの読み取り位置</param>
    /// <param name="typeToConvert">変換先の型</param>
    /// <param name="options">読み取りの設定</param>
    /// <returns>読み取ったLayerMask</returns>
    public override LayerMask Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) {

        switch (reader.TokenType) {

            case JsonTokenType.Number:
                return new LayerMask(reader.GetUInt32());
            case JsonTokenType.String:
                return new LayerMask(GameLayers.FromName(reader.GetString() ?? string.Empty));
            case JsonTokenType.StartArray:
                List<string> names = [];
                while (reader.Read() && reader.TokenType != JsonTokenType.EndArray) {

                    names.Add(reader.TokenType == JsonTokenType.String ? reader.GetString() ?? string.Empty
                        : throw new JsonException("レイヤーの配列には名前（文字列）を並べてください。"));

                }
                return LayerMask.FromNames(names);
            default:
                throw new JsonException("レイヤーには数値・名前・名前の配列のどれかを指定してください。");

        }

    }
    /// <summary>
    /// LayerMaskを数値で書く。
    /// </summary>
    /// <param name="writer">JSONの書き込み先</param>
    /// <param name="value">書くLayerMask</param>
    /// <param name="options">書き込みの設定</param>
    public override void Write(Utf8JsonWriter writer, LayerMask value, JsonSerializerOptions options) => writer.WriteNumberValue(value.Bits);

}
