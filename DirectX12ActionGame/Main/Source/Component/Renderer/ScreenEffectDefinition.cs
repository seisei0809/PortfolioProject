using Seisei3DActionGame.Data;
using Seisei3DActionGame.Framework;
using Seisei3DActionGame.Gameplay;
using System.Numerics;

namespace Seisei3DActionGame.Rendering;

/// <summary>
/// 画面全体へ重ねる演出のData（ScreenEffects/*.screen.json）。 使うPost Process Materialと、その時間とParameterの変化を書く。Shaderを足すだけで新しい演出を作れる。
/// </summary>
public sealed class ScreenEffectDefinition {

    /// <summary>
    /// 演出に使うPost Process MaterialのPack内Pathを取得または設定する。
    /// </summary>
    public string Material { get; set; } = string.Empty;
    /// <summary>
    /// Trackを記述する基準尺の秒数を取得または設定する。再生時に尺を指定しない場合は実再生秒数にもなる。
    /// </summary>
    public float Duration { get; set; }
    /// <summary>
    /// Material Parameter名ごとのKeyframeを取得または設定する。 1つのKeyは [秒, 値] （float）、[秒, x, y, z] （float3）、[秒, x, y, z, w] （float4）のいずれかで、Key同士の間は線形補間する。
    /// </summary>
    public Dictionary<string, List<float[]>> Tracks { get; set; } = [];
    /// <summary>
    /// Player画面UV・基準尺の経過秒・1を渡すfloat4 Parameter名を取得または設定する。空なら渡さない。
    /// </summary>
    public string FrameParameter { get; set; } = string.Empty;
    /// <summary>
    /// 演出中心をPlayerの足元からずらすWorld Offsetを取得または設定する。
    /// </summary>
    public float[] FrameWorldOffset { get; set; } = [0.0f, 0.0f, 0.0f];
    /// <summary>
    /// 値の範囲とKeyframeの並びを検証する。
    /// </summary>
    /// <param name = "logicalPath">Packから読むAssetの相対Path</param>
    public void Validate(string logicalPath) {

        SettingsValidation.Text(Material, $"{logicalPath}.material");
        SettingsValidation.Number(Duration, $"{logicalPath}.duration", 0.0f, inclusiveMinimum: false);
        SettingsValidation.NotNull(Tracks, $"{logicalPath}.tracks", "tracks required");
        SettingsValidation.NotNull(FrameWorldOffset, $"{logicalPath}.frameWorldOffset", "frame world offset required");
        SettingsValidation.Require(FrameWorldOffset.Length == 3 && FrameWorldOffset.All(value => float.IsFinite(value)), $"{logicalPath}.frameWorldOffset", "three finite values required");
        SettingsValidation.NotNull(FrameParameter, $"{logicalPath}.frameParameter", "frame parameter required");
        SettingsValidation.Require(FrameParameter.Length == 0 || ((FrameParameter is ("AmbientColor" or "SpecularColor" or "EmissiveColor" or "ShadeColor" or "CustomVector0" or "CustomVector1")) && !Tracks.ContainsKey(FrameParameter)), $"{logicalPath}.frameParameter", "must be an empty value or a non-track shader parameter");

        foreach ((string name, List<float[]> keys) in Tracks) {

            SettingsValidation.Text(name, $"{logicalPath}.tracks");
            SettingsValidation.NotNull(keys, $"{logicalPath}.tracks.{name}", "track keys required");
            SettingsValidation.Require(keys.Count > 0, $"{logicalPath}.tracks.{name}", "track needs keys");

            // 全Keyの成分数をそろえ、時刻は0以上かつ昇順にする。
            int width = keys[0]?.Length ?? 0;
            float previous = -1.0f;
            foreach (float[] key in keys) {

                SettingsValidation.NotNull(key, $"{logicalPath}.tracks.{name}", "key required");
                SettingsValidation.Require(key.Length == width && (width is 2 or 4 or 5), $"{logicalPath}.tracks.{name}", "key width must be 2, 4 or 5 and identical");
                SettingsValidation.Require(key.All(value => float.IsFinite(value)), $"{logicalPath}.tracks.{name}", "key values must be finite");
                SettingsValidation.Require(key[0] >= 0.0f && key[0] >= previous && key[0] <= Duration + 0.001f, $"{logicalPath}.tracks.{name}", "key times must be ordered within duration");

                previous = key[0];

            }

        }

    }
    /// <summary>
    /// 指定秒でのParameter値を線形補間で求める。最初のKeyより前は最初の値、最後のKeyより後は最後の値を返す。
    /// </summary>
    /// <param name = "keys">登録済み識別キーの一覧</param>
    /// <param name = "time">イベントが発生するTimeline上の秒数</param>
    /// <returns>Parameter値。floatは要素1つ、float3 / float4は要素3または4</returns>
    public static float[] Evaluate(IReadOnlyList<float[]> keys, float time) {

        int count = keys[0].Length - 1;
        if (time <= keys[0][0]) {

            return keys[0][1..];

        }

        for (int index = 1; index < keys.Count; ++index) {

            float[] next = keys[index];
            if (time > next[0]) {

                continue;

            }

            float[] previous = keys[index - 1];
            float span = next[0] - previous[0];
            float k = span > float.Epsilon ? (time - previous[0]) / span : 1.0f;
            float[] result = new float[count];
            for (int component = 0; component < count; ++component) {

                result[component] = previous[component + 1] + (next[component + 1] - previous[component + 1]) * k;

            }

            return result;

        }

        return keys[^1][1..];

    }

}
