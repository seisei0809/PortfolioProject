using System.Text.Json;
using Seisei3DActionGame.Editor;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// ECREVIAの台本・攻撃JSONを汎用の時間軸へ接続する。
/// </summary>
internal static class GameplayTimelineTracks {

    /// <summary>
    /// 攻撃タイムラインで使う種別の表示名を保持する。
    /// </summary>
    private static readonly Dictionary<string, string> attackNames = new(StringComparer.OrdinalIgnoreCase) {
        ["faceTarget"] = "向き合わせ", ["move"] = "移動", ["superArmor"] = "ひるみ無効",
        ["cancel"] = "キャンセル", ["hit"] = "攻撃判定", ["strike"] = "攻撃判定",
        ["projectile"] = "飛び道具", ["weaponTrail"] = "武器の軌跡", ["camera"] = "カメラ",
        ["effect"] = "エフェクト", ["effekseer"] = "エフェクト", ["sound"] = "効果音"
    };
    /// <summary>
    /// 台本を表示する順と、ゲームから参照する合図を保持する。
    /// </summary>
    internal static IReadOnlyList<EditorTimelineTrack> Cinematic { get; } = [
        new("shots", value => Caption(value, "カメラ"), "start", "end", Ordered: true),
        PathTrack("dragon", "ボスの経路"),
        PathTrack("flight", "ボスの飛行経路"),
        PathTrack("player", "プレイヤーの経路"),
        new("dragonAnimations", value => Caption(value, "ボスのClip")),
        new("animations", value => Caption(value, "ボスのClip")),
        new("playerAnimations", value => Caption(value, "プレイヤーのClip")),
        new("playerExpressions", value => Caption(value, "表情")),
        new("timeWarp", value => Caption(value, "再生速度"), Ordered: true),
        new("timeStops", value => Caption(value, "時間停止"), Ordered: true, CanChangeCount: false),
        new("spotlights", value => Caption(value, "スポットライト"), "start", "end"),
        new("screenCues", value => Caption(value, "画面効果"), EndField: "duration", EndIsDuration: true),
        new("effects", value => Caption(value, "エフェクト"), EndField: "stop"),
        new("sounds", value => Caption(value, "効果音")),
        new("volleys", value => Caption(value, "妖精の連射")),
        new("markers", value => Caption(value, "演出の合図"), CanChangeCount: false)
    ];
    /// <summary>
    /// 時間軸上で独立して発火する攻撃区間とイベントを登録する。
    /// </summary>
    internal static IReadOnlyList<EditorTimelineTrack> Attack { get; } = [
        new("windows", value => AttackCaption(value, "区間"), "start", "end"),
        new("events", value => AttackCaption(value, "イベント"), EndField: "duration", EndIsDuration: true)
    ];

    /// <summary>
    /// 足元と向きの経路を、時間順のキーとして登録する。
    /// </summary>
    /// <param name="array">台本内の配列名</param>
    /// <param name="label">表示するトラック名</param>
    /// <returns>経路用の接続定義</returns>
    private static EditorTimelineTrack PathTrack(string array, string label) => new(array, value => Caption(value, label), Ordered: true);
    /// <summary>
    /// 攻撃の種別ごとにトラックを分け、キー名を組み立てる。
    /// </summary>
    /// <param name="value">元JSONの区間またはイベント</param>
    /// <param name="category">区間またはイベントの表示名</param>
    /// <returns>トラック名とキー名</returns>
    private static (string Row, string Label) AttackCaption(JsonElement value, string category) {

        string type = Name(value, "type") ?? category;
        string label = attackNames.GetValueOrDefault(type, type);
        return ($"{category} / {label}", Caption(value, label).Label);

    }
    /// <summary>
    /// 元JSONの参照名を使い、見分けられるキー名を作る。
    /// </summary>
    /// <param name="value">元JSONのキー</param>
    /// <param name="row">トラックの表示名</param>
    /// <returns>トラック名とキー名</returns>
    private static (string Row, string Label) Caption(JsonElement value, string row) => (row,
        Path.GetFileName(Name(value, "clip") ?? Name(value, "name") ?? Name(value, "expression")
            ?? Name(value, "cue") ?? Name(value, "effect") ?? row));
    /// <summary>
    /// 文字列の設定があるときに読み取る。
    /// </summary>
    /// <param name="value">元JSONのキー</param>
    /// <param name="property">設定名</param>
    /// <returns>文字列またはnull</returns>
    private static string? Name(JsonElement value, string property)
        => value.TryGetProperty(property, out JsonElement node) && node.ValueKind == JsonValueKind.String ? node.GetString() : null;

}
