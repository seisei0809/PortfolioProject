using Seisei3DActionGame.Framework;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// ゲーム内の時間の流れる速さをGroupと個別の対象ごとに決めるSceneの窓口。
/// Characterは自分のGroup名（Profileの timeGroup）でこの倍率を問い合わせ、状態・移動・Timeline・Hit Stop・Animationの進みへ掛ける。
/// 実時間で進むもの（Player、Camera、UI、画面演出）は問い合わせないため影響を受けない。
/// 倍率は、Groupごとの基準倍率、時間を区切って重ねる減速Layer、対象ごとの倍率の積で決まる。
/// </summary>
[SceneComponent("WorldTime")]
public sealed class WorldTime : Component {

    /// <summary>
    /// Groupごとの基準倍率を保持する。登録がないGroupは1。
    /// </summary>
    private readonly Dictionary<string, float> _groupScales = new(StringComparer.Ordinal);
    /// <summary>
    /// 対象ごとの倍率を保持する。対象の同一性（参照）で区別する。
    /// </summary>
    private readonly Dictionary<object, float> _objectScales = new(ReferenceEqualityComparer.Instance);
    /// <summary>
    /// 時間を区切って重ねる減速Layerを名前ごとに保持する。
    /// </summary>
    private readonly Dictionary<string, SlowLayer> _layers = new(StringComparer.Ordinal);

    /// <summary>
    /// 減速Layerが1つでも有効かを取得する。
    /// </summary>
    public bool HasActiveLayer => _layers.Count > 0;

    /// <summary>
    /// 減速Layerを実時間で進め、終わったLayerを取り除く。
    /// </summary>
    /// <param name = "deltaSeconds">実時間の経過秒数</param>
    public override void Update(float deltaSeconds) {

        if (_layers.Count == 0) {

            return;

        }

        List<string>? finished = null;
        foreach ((string name, SlowLayer layer)in _layers) {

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
    /// 指定したGroupと対象に掛かる時間倍率を求める。
    /// </summary>
    /// <param name = "group">時間Group名</param>
    /// <param name = "owner">個別の倍率を調べる対象。不要ならnull</param>
    /// <returns>0以上の時間倍率</returns>
    public float GetScale(string group, object? owner = null) {

        float scale = _groupScales.TryGetValue(group, out float groupScale) ? groupScale : 1.0f;
        // 複数のLayerが重なった時は、一番遅いものに合わせる。
        float layerScale = 1.0f;
        foreach (SlowLayer layer in _layers.Values) {

            if (!layer.ExemptGroups.Contains(group)) {

                layerScale = MathF.Min(layerScale, layer.CurrentScale);

            }

        }

        scale *= layerScale;
        if (owner is not null && _objectScales.TryGetValue(owner, out float objectScale)) {

            scale *= objectScale;

        }

        return scale;

    }
    /// <summary>
    /// Groupの基準倍率を設定する。1を指定すると基準倍率を取り除く。
    /// </summary>
    /// <param name = "group">時間Group名</param>
    /// <param name = "scale">0以上の倍率</param>
    public void SetGroupScale(string group, float scale) {

        ArgumentException.ThrowIfNullOrWhiteSpace(group);
        ValidateScale(scale);
        if (scale == 1.0f) {

            _groupScales.Remove(group);
            return;

        }

        _groupScales[group] = scale;

    }
    /// <summary>
    /// 対象ごとの倍率を設定する。1を指定すると取り除く。
    /// </summary>
    /// <param name = "owner">倍率を掛ける対象</param>
    /// <param name = "scale">0以上の倍率</param>
    public void SetObjectScale(object owner, float scale) {

        ArgumentNullException.ThrowIfNull(owner);
        ValidateScale(scale);
        if (scale == 1.0f) {

            _objectScales.Remove(owner);
            return;

        }

        _objectScales[owner] = scale;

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
        if (!float.IsFinite(holdSeconds) || holdSeconds < 0.0f || !float.IsFinite(easeSeconds) || easeSeconds < 0.0f) {

            throw new ArgumentOutOfRangeException(nameof(holdSeconds));

        }

        _layers[layer] = new WorldTime.SlowLayer.Builder().WithScale(scale).WithHoldSeconds(holdSeconds).WithEaseSeconds(easeSeconds).WithExemptGroups(new HashSet<string>(exemptGroups ?? [], StringComparer.Ordinal)).Build();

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
        _groupScales.Clear();
        _objectScales.Clear();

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
                return _scale + (1.0f - _scale) * (k * k * (3.0f - 2.0f * k));

            }

        }

        /// <summary>
        /// 検証済みBuilderの値を、このSlowLayerへ固定する。
        /// </summary>
        /// <param name = "builder">必須項目を確認した構築設定</param>
        private SlowLayer(Builder builder) {

            float scale = builder.Scale;
            float holdSeconds = builder.HoldSeconds;
            float easeSeconds = builder.EaseSeconds;
            HashSet<string> exemptGroups = builder.ExemptGroups;
            _scale = scale;
            HoldSeconds = holdSeconds;
            EaseSeconds = easeSeconds;
            ExemptGroups = exemptGroups;

        }

        /// <summary>
        /// SlowLayerの依存と開始設定を名前付きで組み立てる。
        /// </summary>
        public sealed class Builder {

            /// <summary>
            /// Scaleを明示的に指定したかを保持する。
            /// </summary>
            private bool _hasScale;
            /// <summary>
            /// HoldSecondsを明示的に指定したかを保持する。
            /// </summary>
            private bool _hasHoldSeconds;
            /// <summary>
            /// EaseSecondsを明示的に指定したかを保持する。
            /// </summary>
            private bool _hasEaseSeconds;
            /// <summary>
            /// 減速から除外する時間Groupの集合を保持する。
            /// </summary>
            private HashSet<string>? _exemptGroups;

            /// <summary>
            /// 今回適用する速度または演出の倍率を保持する。
            /// </summary>
            internal float Scale { get; private set; }
            /// <summary>
            /// HoldSecondsとして使用する秒数を保持する。
            /// </summary>
            internal float HoldSeconds { get; private set; }
            /// <summary>
            /// EaseSecondsとして使用する秒数を保持する。
            /// </summary>
            internal float EaseSeconds { get; private set; }
            /// <summary>
            /// 減速から除外する時間Groupの集合を保持する。
            /// </summary>
            internal HashSet<string> ExemptGroups => _exemptGroups!;

            /// <summary>
            /// 今回適用する速度または演出の倍率を指定する。
            /// </summary>
            /// <param name = "value">今回適用する速度または演出の倍率</param>
            /// <returns>このBuilder</returns>
            public Builder WithScale(float value) {

                Scale = value;
                _hasScale = true;
                return this;

            }
            /// <summary>
            /// HoldSecondsとして使用する秒数を指定する。
            /// </summary>
            /// <param name = "value">HoldSecondsとして使用する秒数</param>
            /// <returns>このBuilder</returns>
            public Builder WithHoldSeconds(float value) {

                HoldSeconds = value;
                _hasHoldSeconds = true;
                return this;

            }
            /// <summary>
            /// EaseSecondsとして使用する秒数を指定する。
            /// </summary>
            /// <param name = "value">EaseSecondsとして使用する秒数</param>
            /// <returns>このBuilder</returns>
            public Builder WithEaseSeconds(float value) {

                EaseSeconds = value;
                _hasEaseSeconds = true;
                return this;

            }
            /// <summary>
            /// 減速から除外する時間Groupの集合を指定する。
            /// </summary>
            /// <param name = "value">減速から除外する時間Groupの集合</param>
            /// <returns>このBuilder</returns>
            public Builder WithExemptGroups(HashSet<string> value) {

                _exemptGroups = value;
                return this;

            }
            /// <summary>
            /// 不足項目をまとめて検証し、構築値を固定する。
            /// </summary>
            /// <returns>検証済みのSlowLayer</returns>
            public SlowLayer Build() {

                List<string> missing = [];
                if (!_hasScale) {

                    missing.Add(nameof(Scale));

                }

                if (!_hasHoldSeconds) {

                    missing.Add(nameof(HoldSeconds));

                }

                if (!_hasEaseSeconds) {

                    missing.Add(nameof(EaseSeconds));

                }

                if (_exemptGroups is null) {

                    missing.Add(nameof(ExemptGroups));

                }

                if (missing.Count > 0) {

                    throw new InvalidOperationException("SlowLayer.Builder missing: " + string.Join(", ", missing));

                }

                return new SlowLayer(this);

            }

        }

    }

}
