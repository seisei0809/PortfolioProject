using Seisei3DActionGame.Framework;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// ゲーム内の時間の流れる速さをGroupと個別の対象ごとに決めるSceneの窓口。
/// Characterは自分のGroup名（Profileの timeGroup）でこの倍率を問い合わせ、状態・移動・Timeline・Hit Stop・Animationの進みへ掛ける。
/// 実時間で進むもの（Player、Camera、UI、画面演出）は問い合わせないため影響を受けない。
/// 倍率は、時間を区切って重ねる減速Layerのうち、そのGroupに掛かる一番遅い値で決まる。
/// </summary>
[SceneComponent("WorldTime")]
public sealed class WorldTime : Component {

    /// <summary>
    /// 時間を区切って重ねる減速Layerを名前ごとに保持する。
    /// </summary>
    private readonly Dictionary<string, SlowLayer> _layers = new(StringComparer.Ordinal);

    /// <summary>
    /// 減速Layerを実時間で進め、終わったLayerを取り除く。
    /// </summary>
    /// <param name = "deltaSeconds">実時間の経過秒数</param>
    public override void Update(float deltaSeconds) {

        if (_layers.Count == 0) {

            return;

        }

        List<string>? finished = null;
        foreach ((string name, SlowLayer layer) in _layers) {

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
        foreach (SlowLayer layer in _layers.Values) {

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

            throw new ArgumentOutOfRangeException(nameof(holdSeconds), "Hold seconds must be finite and not negative.");

        }

        if (!float.IsFinite(easeSeconds) || easeSeconds < 0.0f) {

            throw new ArgumentOutOfRangeException(nameof(easeSeconds), "Ease seconds must be finite and not negative.");

        }

        _layers[layer] = new SlowLayer(scale, holdSeconds, easeSeconds, new HashSet<string>(exemptGroups ?? [], StringComparer.Ordinal));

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

            throw new ArgumentOutOfRangeException(nameof(scale), "Time scale must be finite and not negative.");

        }

    }
    /// <summary>
    /// 時間を区切って重ねる減速の状態。
    /// </summary>
    private sealed class SlowLayer {

        /// <summary>
        /// 減速中の倍率を保持する。
        /// </summary>
        private readonly float _scale;

        /// <summary>
        /// 倍率を保つ秒数を保持する。
        /// </summary>
        public float HoldSeconds { get; }
        /// <summary>
        /// 保った後に1へ戻る秒数を保持する。
        /// </summary>
        public float EaseSeconds { get; }
        /// <summary>
        /// 減速しないGroup名を保持する。
        /// </summary>
        public HashSet<string> ExemptGroups { get; }
        /// <summary>
        /// 始まってからの経過秒数を取得または設定する。
        /// </summary>
        public float Elapsed { get; set; }
        /// <summary>
        /// 今の倍率を取得する。保持中は減速中の倍率、戻る間はSmoothstepで1へ近づく。
        /// </summary>
        public float CurrentScale {

            get {

                if (Elapsed <= HoldSeconds || EaseSeconds <= 0.0f) {

                    return _scale;

                }

                float k = Math.Clamp((Elapsed - HoldSeconds) / EaseSeconds, 0.0f, 1.0f);
                return _scale + (1.0f - _scale) * (GameMath.SmoothStep(k));

            }

        }

        /// <summary>
        /// 減速Layerの設定を固定する。値の検証は呼び出し側のSlowで済ませる。
        /// </summary>
        /// <param name = "scale">減速中の倍率</param>
        /// <param name = "holdSeconds">倍率を保つ実時間の秒数</param>
        /// <param name = "easeSeconds">通常の倍率へ戻す実時間の秒数</param>
        /// <param name = "exemptGroups">減速から除外する時間Groupの集合</param>
        public SlowLayer(float scale, float holdSeconds, float easeSeconds, HashSet<string> exemptGroups) {

            _scale = scale;
            HoldSeconds = holdSeconds;
            EaseSeconds = easeSeconds;
            ExemptGroups = exemptGroups;

        }

    }

}
