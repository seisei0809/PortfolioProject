using System.Text.Json;
using System.Text.Json.Serialization;

namespace Seisei3DActionGame.Data;

/// <summary>
/// JSONの種類IDから派生型の設定を選んで読む汎用のConverter。種類と型の対応は外から渡す。
/// </summary>
/// <typeparam name = "T">派生型をまとめる基底の設定型</typeparam>
internal sealed class RegistryJsonConverter<T> : JsonConverter<T> where T : class {

    /// <summary>
    /// 種類IDから派生設定の型を解決する関数を保持する。
    /// </summary>
    private readonly Func<string, Type> _resolveSettingsType;
    /// <summary>
    /// エラー表示に使う設定の名前を保持する。
    /// </summary>
    private readonly string _label;
    /// <summary>
    /// 未知のJSON項目を拒否するかどうかを保持する。
    /// </summary>
    private readonly bool _disallowUnmappedMembers;

    /// <summary>
    /// 種類IDから派生型を解決するConverterを作る。
    /// </summary>
    /// <param name = "resolveSettingsType">種類IDから派生設定の型を返す関数</param>
    /// <param name = "label">エラー表示に使う設定の名前</param>
    /// <param name = "disallowUnmappedMembers">未知のJSON項目を拒否するか</param>
    public RegistryJsonConverter(Func<string, Type> resolveSettingsType, string label, bool disallowUnmappedMembers) {

        _resolveSettingsType = resolveSettingsType;
        _label = label;
        _disallowUnmappedMembers = disallowUnmappedMembers;

    }
    /// <summary>
    /// 種類IDで派生型を選び、その型としてJSONを読む。
    /// </summary>
    /// <param name = "reader">JSONの読み取り位置を持つReader</param>
    /// <param name = "typeToConvert">変換先の設定型</param>
    /// <param name = "options">JSON Serializerの変換規則</param>
    /// <returns>型付き設定</returns>
    public override T Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) {

        using JsonDocument document = JsonDocument.ParseValue(ref reader);
        string type = JsonTypeDiscriminator.Read(document.RootElement, _label);
        Type settingsType = _resolveSettingsType(type);
        JsonSerializerOptions readOptions = _disallowUnmappedMembers ? new JsonSerializerOptions(options) { UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow } : options;
        return (T)(document.RootElement.Deserialize(settingsType, readOptions) ?? throw new JsonException($"{_label}の設定がnullです。"));

    }
    /// <summary>
    /// 実際の派生設定の型として値を書き出す。
    /// </summary>
    /// <param name = "writer">JSONを書き出すWriter</param>
    /// <param name = "value">書き出す設定</param>
    /// <param name = "options">JSON Serializerの変換規則</param>
    public override void Write(Utf8JsonWriter writer, T value,
        JsonSerializerOptions options) => JsonSerializer.Serialize(writer, value, value.GetType(), options);

}
