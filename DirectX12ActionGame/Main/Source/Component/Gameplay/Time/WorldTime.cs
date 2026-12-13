using Seisei3DActionGame.Framework;

using Seisei3DActionGame.Native;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// Groupと対象に重なる減速要求から時間倍率を返す。実時間で更新するUIやカメラの時計は変更しない。
/// </summary>
[SceneComponent("WorldTime")]
public sealed class WorldTime : Component {

    /// <summary>
    /// 時間を区切って重ねる減速Layerを名前ごとに保持する。
    /// </summary>
    private readonly Dictionary<object, WorldTimeLayer> _layers = [];
    /// <summary>
    /// 時間グループに結び付けた粒子を保持する。粒子の解放は生成元が行う。
    /// </summary>
    private readonly List<(NativeParticleEffect Effect, string Group, float Scale)> _particles = [];

    /// <summary>
    /// 減速Layerを実時間で進め、終わったLayerを取り除く。
    /// </summary>
    /// <param name="deltaSeconds">実時間の経過秒数</param>
    public override void Update(float deltaSeconds) {

        if (_layers.Count == 0) {

            return;

        }

        // Sceneの再生速度を除いた実時間で停止の解除までを数える。
        float elapsed = Scene.TimeScale > 0.0f ? deltaSeconds / Scene.TimeScale : 0.0f;
        List<object>? finished = null;
        foreach ((object name, WorldTimeLayer layer) in _layers) {

            layer.Elapsed += elapsed;
            if (layer.Elapsed >= layer.HoldSeconds + layer.EaseSeconds) {

                (finished ??= []).Add(name);

            }

        }

        if (finished is not null) {

            foreach (object name in finished) {

                _layers.Remove(name);

            }

        }


    }
    /// <summary>
    /// 指定したGroupに掛かる時間倍率を求める。
    /// </summary>
    /// <param name="group">時間Group名</param>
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
    /// <param name="layer">Layer</param>
    /// <param name="scale">今回適用する速度または演出の倍率</param>
    /// <param name="holdSeconds">減速倍率を維持する実時間の秒数</param>
    /// <param name="easeSeconds">通常の時間倍率へ戻す実時間の秒数</param>
    /// <param name="exemptGroups">減速から除外する時間Groupの集合</param>
    /// <param name="linear">trueなら通常の倍率へ一定の割合で戻す。falseなら戻り始めと戻り際をなめらかにする</param>
    public void Slow(string layer, float scale, float holdSeconds, float easeSeconds, IEnumerable<string>? exemptGroups = null, bool linear = false) {

        ArgumentException.ThrowIfNullOrWhiteSpace(layer);
        SetLayer(layer, scale, holdSeconds, easeSeconds, exemptGroups, linear);

    }
    /// <summary>
    /// 時間グループを停止し、実時間で元の速度へ戻す。
    /// </summary>
    /// <param name="owner">停止の登録名または再生元</param>
    /// <param name="timing">停止と復帰に使う実時間</param>
    /// <param name="exemptGroups">停止から除く時間グループ</param>
    internal void StopGroups(object owner, TimeStopTiming timing, IEnumerable<string> exemptGroups) =>
        SetLayer(owner, 0.0f, timing.HoldSeconds, timing.RecoverSeconds, exemptGroups, linear: true);
    /// <summary>
    /// 指定したLayerが停止を保っているかを調べる。
    /// </summary>
    /// <param name="layer">停止を登録した名前</param>
    /// <returns>このLayerの時間倍率が0ならtrue</returns>
    internal bool IsStopped(string layer) => _layers.TryGetValue(layer, out WorldTimeLayer? active) && active.CurrentScale == 0.0f;
    /// <summary>
    /// 台本が所有する時間停止を解除する。
    /// </summary>
    /// <param name="owner">時間停止を登録した台本</param>
    internal void ReleaseOwnedLayer(object owner) => _layers.Remove(owner);

    /// <summary>
    /// 時間グループに掛ける倍率の保持と復帰を登録する。
    /// </summary>
    /// <param name="layer">減速要求のキー</param>
    /// <param name="scale">保持中の倍率</param>
    /// <param name="holdSeconds">倍率を保持する実秒数</param>
    /// <param name="easeSeconds">復帰に掛ける実秒数</param>
    /// <param name="exemptGroups">減速しないグループ</param>
    /// <param name="linear">一定の割合で戻すか</param>
    private void SetLayer(object layer, float scale, float holdSeconds, float easeSeconds, IEnumerable<string>? exemptGroups, bool linear) {

        ValidateScale(scale);
        if (!float.IsFinite(holdSeconds) || holdSeconds < 0.0f) {

            throw new ArgumentOutOfRangeException(nameof(holdSeconds), "保持時間には0以上の有限値を指定してください。");

        }

        if (!float.IsFinite(easeSeconds) || easeSeconds < 0.0f) {

            throw new ArgumentOutOfRangeException(nameof(easeSeconds), "補間時間には0以上の有限値を指定してください。");

        }

        _layers[layer] = new WorldTimeLayer(scale, holdSeconds, easeSeconds, new HashSet<string>(exemptGroups ?? [], StringComparer.Ordinal), linear);

    }
    /// <summary>
    /// Layerを途中で取り除く。
    /// </summary>
    /// <param name="layer">Layer名</param>
    public void Release(string layer) {

        _layers.Remove(layer);

    }
    /// <summary>
    /// 指定したLayerが有効かを調べる。
    /// </summary>
    /// <param name="layer">Layer名</param>
    /// <returns>有効ならtrue</returns>
    public bool IsActive(string layer) => _layers.ContainsKey(layer);
    /// <summary>
    /// すべてのLayerと倍率を取り除く。再戦時に使う。
    /// </summary>
    public void Clear() {

        _layers.Clear();

    }
    /// <summary>
    /// 呼び出し元が所有する粒子を指定グループに結び付ける。
    /// </summary>
    /// <param name="effect">再生中の粒子</param>
    /// <param name="group">粒子の時間グループ</param>
    internal void TrackParticle(NativeParticleEffect effect, string group) {

        float scale = GetScale(group);
        _particles.Add((effect, group, scale));
        effect.SetTimeScale(scale);

    }
    /// <summary>
    /// 戦闘と演出の更新後、粒子の時間倍率をNativeへ渡す。
    /// </summary>
    public override void PrePhysicsUpdate() {

        for (int index = _particles.Count - 1; index >= 0; index--) {

            (NativeParticleEffect effect, string group, float applied) = _particles[index];
            if (effect.IsDisposed) {

                _particles.RemoveAt(index);
                continue;

            }

            float scale = GetScale(group);
            if (scale != applied) {

                effect.SetTimeScale(scale);
                _particles[index] = (effect, group, scale);

            }

        }

    }
    /// <summary>
    /// 倍率が0以上の有限値かを検証する。
    /// </summary>
    /// <param name="scale">検証する倍率</param>
    private static void ValidateScale(float scale) {

        if (!float.IsFinite(scale) || scale < 0.0f) {

            throw new ArgumentOutOfRangeException(nameof(scale), "時間の倍率には0以上の有限値を指定してください。");

        }

    }

}
