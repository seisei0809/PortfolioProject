using System.Text.Json;
using System.Text.Json.Serialization;
using Seisei3DActionGame.Gameplay;

namespace Seisei3DActionGame.Data;

/// <summary>
/// 登録されたTypeから型付きTimelineイベントを読み込む。
/// </summary>
internal sealed class TimelineEventJsonConverter : JsonConverter<TimelineEvent> {

    /// <summary>
    /// Type登録表を使って派生設定を読む。
    /// </summary>
    /// <param name = "reader">JSONの読み取り位置を持つReader</param>
    /// <param name = "typeToConvert">変換先の設定型</param>
    /// <param name = "options">JSON Serializerの変換規則</param>
    /// <returns>型付き設定</returns>
    public override TimelineEvent Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) {

        using JsonDocument document = JsonDocument.ParseValue(ref reader);
        string type = JsonTypeDiscriminator.Read(document.RootElement, "Timeline event");
        Type settingsType = TimelineEventRegistry.Get(type).DataType;
        return (TimelineEvent)(document.RootElement.Deserialize(settingsType, new JsonSerializerOptions(options) { UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow }) ?? throw new JsonException("Null event settings."));

    }
    /// <summary>
    /// 実際の派生設定の値を書き出す。
    /// </summary>
    /// <param name = "writer">JSONを書き出すWriter</param>
    /// <param name = "value">この項目に指定する値</param>
    /// <param name = "options">JSON Serializerの変換規則</param>
    public override void Write(Utf8JsonWriter writer, TimelineEvent value, JsonSerializerOptions options) => JsonSerializer.Serialize(writer, value, value.GetType(), options);

}
