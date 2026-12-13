using System.Text.Json;
using Seisei3DActionGame.Editor;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 選択した攻撃イベントを、配置・範囲・再生の設定として右パネルへ渡す。
/// </summary>
internal static class EditorAttackInspector {

    /// <summary>
    /// 座標と判定の大きさを、被弾時の設定などより先に表示する。
    /// </summary>
    private static readonly string[] primaryFields = [
        "offset", "rotation", "yaw", "radius", "angle", "width", "length", "startRadius", "thickness",
        "maxHeight", "depthBelow", "splashRadius", "splashHeight", "scale", "effectScale", "startEffectScale",
        "telegraphSeconds", "lockDirectionAt", "splashDuration"
    ];

    /// <summary>
    /// 時間軸が編集する時刻を除き、選択した区間やイベントの設定だけを集める。
    /// </summary>
    /// <param name="source">元のタイムラインJSON</param>
    /// <param name="key">時間軸で選択しているキー</param>
    /// <param name="fields">調整を許可したJSONの設定</param>
    /// <returns>右パネルで編集する設定</returns>
    internal static List<EditorField> Read(string source, EditorTimelineKey key, IEnumerable<EditorField> fields) {

        string prefix = key.Pointer + "/";
        string start = prefix + key.Track.StartField;
        string? end = key.End > key.Start ? prefix + key.Track.EndField : null;
        List<EditorField> visible = fields.Where(field => field.Pointer.StartsWith(prefix, StringComparison.Ordinal)
            && field.Pointer != start && field.Pointer != end).ToList();
        using JsonDocument document = EditorJsonDocument.Parse(source);
        if (document.RootElement.TryGetProperty(key.Track.ArrayName, out JsonElement items) && key.Index < items.GetArrayLength()) {

            JsonElement item = items[key.Index];
            AddDefaults(item, key.Pointer, visible);

        }

        return visible.Where(field => KeepTime(field.Pointer[prefix.Length..]))
            .OrderBy(field => Priority(field.Pointer[prefix.Length..]))
            .Select(field => field with { Label = Label(field, prefix) }).ToList();

    }

    /// <summary>
    /// ゲームが既定値で読む位置や拡大率を表示し、編集する時だけ元JSONへ追加できるようにする。
    /// </summary>
    /// <param name="item">元の区間またはイベント</param>
    /// <param name="pointer">イベントへのJSON Pointer</param>
    /// <param name="fields">右パネルへ表示する項目</param>
    private static void AddDefaults(JsonElement item, string pointer, List<EditorField> fields) {

        string? type = EventType(item);
        if (type is not null) {

            switch (type) {
                case "effect":
                case "effekseer":
                    AddVector(item, pointer, "offset", "位置のずれ (m)", fields);
                    AddVector(item, pointer, "rotation", "角度の補正 (度)", fields);
                    if (type == "effekseer") {

                        AddScalar(item, pointer, "scale", "エフェクトの倍率", new EffekseerTimelineEvent().Scale, fields);

                    }
                    break;
                case "strike":
                    if (item.TryGetProperty("startEffect", out JsonElement effect) && effect.GetString() is { Length: > 0 }) {

                        AddScalar(item, pointer, "startEffectScale", "攻撃発生時のエフェクト倍率", new StrikeTimelineEvent().StartEffectScale, fields);

                    }
                    break;
                case "projectile":
                    AddScalar(item, pointer, "splashDuration", "着弾判定の持続時間 (秒)", new ProjectileTimelineEvent().SplashDuration, fields);
                    break;
            }

        }
        foreach (string key in new[] { "impactEvents", "finalEvents" }) {

            if (!item.TryGetProperty(key, out JsonElement events)) {

                continue;

            }
            int index = 0;
            foreach (JsonElement effect in events.EnumerateArray()) {

                AddDefaults(effect, $"{pointer}/{key}/{index++}", fields);

            }

        }

    }
    /// <summary>
    /// 元JSONからイベントの種類を読む。
    /// </summary>
    /// <param name="item">区間またはイベント</param>
    /// <returns>イベントの種類</returns>
    private static string? EventType(JsonElement item) => item.TryGetProperty("type", out JsonElement type)
        ? type.GetString()?.ToLowerInvariant() : null;
    /// <summary>
    /// 省略された三軸の初期値を、各軸の入力欄として用意する。
    /// </summary>
    /// <param name="item">設定を持つイベント</param>
    /// <param name="pointer">イベントへのJSON Pointer</param>
    /// <param name="name">座標または回転のキー</param>
    /// <param name="label">入力欄の名前</param>
    /// <param name="fields">表示する項目</param>
    private static void AddVector(JsonElement item, string pointer, string name, string label, List<EditorField> fields) {

        if (item.TryGetProperty(name, out _)) {

            return;

        }
        EditorJsonPropertyDefault initial = new(pointer, name, "[0, 0, 0]");
        for (int axis = 0; axis < 3; ++axis) {

            fields.Add(new EditorField($"{pointer}/{name}/{axis}", label, 0.0, false, true, initial));

        }

    }
    /// <summary>
    /// ゲームが既定値を持つ数値について、JSONにキーがなければ入力欄を補う。
    /// </summary>
    /// <param name="item">設定を持つイベント</param>
    /// <param name="pointer">イベントへのJSON Pointer</param>
    /// <param name="name">数値のキー</param>
    /// <param name="label">入力欄の名前</param>
    /// <param name="value">ゲームでの既定値</param>
    /// <param name="fields">表示する項目</param>
    private static void AddScalar(JsonElement item, string pointer, string name, string label, float value, List<EditorField> fields) {

        if (!item.TryGetProperty(name, out _)) {

            fields.Add(new EditorField($"{pointer}/{name}", label, value, false, false, new(pointer, name, JsonSerializer.Serialize(value))));

        }

    }
    /// <summary>
    /// 命中や着弾と同時に実行されるイベントの時刻欄を省く。
    /// </summary>
    /// <param name="suffix">選択キーからの相対JSON Pointer</param>
    /// <returns>右パネルで編集できるならtrue</returns>
    private static bool KeepTime(string suffix) => !suffix.EndsWith("/time", StringComparison.Ordinal)
        || (!suffix.StartsWith("finalEvents/", StringComparison.Ordinal) && !suffix.StartsWith("impactEvents/", StringComparison.Ordinal));
    /// <summary>
    /// 時間軸から選択したイベントでは、配置と大きさの値から順に表示する。
    /// </summary>
    /// <param name="suffix">選択キーからの相対JSON Pointer</param>
    /// <returns>小さいほど先になる表示順位</returns>
    private static int Priority(string suffix) {

        int position = Array.IndexOf(primaryFields, suffix.Split('/', 2)[0]);
        return position >= 0 ? position : primaryFields.Length;

    }
    /// <summary>
    /// JSON Pointerに代えて、効果の発生条件と編集する軸を表示する。
    /// </summary>
    /// <param name="field">現在表示する設定</param>
    /// <param name="prefix">選択キーのJSON Pointerと区切り</param>
    /// <returns>右パネルの表示名</returns>
    private static string Label(EditorField field, string prefix) {

        string label = field.Label.Split("  ", 2)[0];
        string[] path = field.Pointer[prefix.Length..].Split('/');
        for (int index = 0; index + 1 < path.Length; ++index) {

            string? group = path[index] switch {
                "impactEvents" => "着弾時",
                "finalEvents" => "命中時",
                _ => null
            };
            if (group is not null && int.TryParse(path[index + 1], out int ordinal)) {

                label = $"{group} {ordinal + 1} / {label}";

            }

        }
        if (path.Length > 1 && path[^2] is "offset" or "rotation" or "stretch" or "launchDirection" && path[^1] is "0" or "1" or "2") {

            label += $" {"XYZ"[path[^1][0] - '0']}";

        }
        return label;

    }

}
