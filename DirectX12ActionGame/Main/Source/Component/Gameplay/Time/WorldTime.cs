using Seisei3DActionGame.Framework;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// Groupと対象に重なる減速要求から時間倍率を返す。実時間で更新するUIやカメラの時計は変更しない。
/// </summary>
[SceneComponent("WorldTime")]
public sealed class WorldTime : Component {

    /// <summary>
    /// 時間を区切って重ねる減速Layerを名前ごとに保持する。
    /// </summary>
    private readonly Dictionary<string, WorldTimeLayer> _layers = new(StringComparer.Ordinal);

    /// <summary>
    /// 減速Layerを実時間で進め、終わったLayerを取り除く。
    /// </summary>
    /// <param name = "deltaSeconds">実時間の経過秒数</param>
    public override void Update(float deltaSeconds) {

        if (_layers.Count == 0) {

            return;

        }

        List<string>? finished = null;
        foreach ((string name, WorldTimeLayer layer) in _layers) {

            layer.Elapsed += deltaSeconds;
            if (layer.Elapsed >= layer.HoldSeconds + layer.EaseSeconds) {

                (finished ??= []).Add(name);

            }

        }

        if (finished is not null) {

            foreach (string name in finished) {

                _layers.Remove(name);

            }

        }

    }
    /// <summary>
    /// 指定したGroupに掛かる時間倍率を求める。
    /// </summary>
    /// <param name = "group">時間Group名</param>
    /// <returns>0以上の時間倍率</returns>
    public float GetScale(string group) {

        // 複数のLayerが重なった時は、一番遅いものに合わせる。
        float layerScale = 1.0f;
        foreach (WorldTimeLayer layer in _layers.Values) {

            if (!layer.ExemptGroups.Contains(group)) {

                layerScale = MathF.Min(layerScale, layer.CurrentScale);

            }

        }

        return layerScale;

    }
    /// <summary>
    /// 対象Groupの時間倍率を下げ、実時間で保持と復帰を進める。
    /// </summary>
    /// <param name = "layer">Layer</param>
    /// <param name = "scale">今回適用する速度または演出の倍率</param>
    /// <param name = "holdSeconds">減速倍率を維持する実時間の秒数</param>
    /// <param name = "easeSeconds">通常の時間倍率へ戻す実時間の秒数</param>
    /// <param name = "exemptGroups">減速から除外する時間Groupの集合</param>
    public void Slow(string layer, float scale, float holdSeconds, float easeSeconds, IEnumerable<string>? exemptGroups = null) {

        ArgumentException.ThrowIfNullOrWhiteSpace(layer);
        ValidateScale(scale);
        if (!float.IsFinite(holdSeconds) || holdSeconds < 0.0f) {

            throw new ArgumentOutOfRangeException(nameof(holdSeconds), "保持時間には0以上の有限値を指定してください。");

        }

        if (!float.IsFinite(easeSeconds) || easeSeconds < 0.0f) {

            throw new ArgumentOutOfRangeException(nameof(easeSeconds), "補間時間には0以上の有限値を指定してください。");

        }

        _layers[layer] = new WorldTimeLayer(scale, holdSeconds, easeSeconds, new HashSet<string>(exemptGroups ?? [], StringComparer.Ordinal));

    }
    /// <summary>
    /// Layerを途中で取り除く。
    /// </summary>
    /// <param name = "layer">Layer名</param>
    public void Release(string layer) {

        _layers.Remove(layer);

    }
    /// <summary>
    /// 指定したLayerが有効かを調べる。
    /// </summary>
    /// <param name = "layer">Layer名</param>
    /// <returns>有効ならtrue</returns>
    public bool IsActive(string layer) => _layers.ContainsKey(layer);
    /// <summary>
    /// すべてのLayerと倍率を取り除く。再戦時に使う。
    /// </summary>
    public void Clear() {

        _layers.Clear();

    }

    /// <summary>
    /// 倍率が0以上の有限値かを検証する。
    /// </summary>
    /// <param name = "scale">検証する倍率</param>
    private static void ValidateScale(float scale) {

        if (!float.IsFinite(scale) || scale < 0.0f) {

            throw new ArgumentOutOfRangeException(nameof(scale), "時間の倍率には0以上の有限値を指定してください。");

        }

    }

}
