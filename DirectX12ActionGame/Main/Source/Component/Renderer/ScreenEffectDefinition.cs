using Seisei3DActionGame.Data;
using Seisei3DActionGame.Framework;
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

        if (string.IsNullOrWhiteSpace(Material) || !float.IsFinite(Duration) || Duration <= 0.0f || Tracks is null || FrameWorldOffset is null || FrameWorldOffset.Length != 3 || FrameWorldOffset.Any(value => !float.IsFinite(value)) || FrameParameter is null || (FrameParameter.Length > 0 && (FrameParameter is not ("AmbientColor" or "SpecularColor" or "EmissiveColor" or "ShadeColor" or "CustomVector0" or "CustomVector1") || Tracks.ContainsKey(FrameParameter)))) {

            throw new InvalidDataException($"Screen effect values are invalid: {logicalPath}");

        }

        foreach ((string name, List<float[]> keys)in Tracks) {

            if (string.IsNullOrWhiteSpace(name) || keys is null || keys.Count == 0) {

                throw new InvalidDataException($"Screen effect track needs keys: {logicalPath} ({name})");

            }

            // 全Keyの成分数をそろえ、時刻は0以上かつ昇順にする。
            int width = keys[0]?.Length ?? 0;
            float previous = -1.0f;
            foreach (float[] key in keys) {

                if (key is null || key.Length != width || (width != 2 && width != 4 && width != 5) || key.Any(value => !float.IsFinite(value)) || key[0] < 0.0f || key[0] < previous || key[0] > Duration + 0.001f) {

                    throw new InvalidDataException($"Screen effect keys are invalid: {logicalPath} ({name})");

                }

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
