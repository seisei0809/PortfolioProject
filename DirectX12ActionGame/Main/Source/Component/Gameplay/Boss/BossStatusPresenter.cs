namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// ボスのHUDへ渡す表示用の状態を組み立てる。HUDの表示の可否（登場の後に出す）もここで保持する。
/// </summary>
internal sealed class BossStatusPresenter {

    /// <summary>
    /// 表示用の値を読むボスを保持する。
    /// </summary>
    private readonly BossController _boss;
    /// <summary>
    /// ゲージを表示する状態かを保持する。登場演出の咆哮と同時に表示へ切り替える。
    /// </summary>
    private bool _hudVisible;

    /// <summary>
    /// 表示用の値を読むボスを受け取る。
    /// </summary>
    /// <param name="boss">表示の元になるボス</param>
    internal BossStatusPresenter(BossController boss) {

        _boss = boss;

    }
    /// <summary>
    /// ゲージを表示する状態にする。登場演出の咆哮と同時に呼ぶ。
    /// </summary>
    internal void ShowHud() => _hudVisible = true;
    /// <summary>
    /// 再戦の初期化で、ゲージを隠す状態へ戻す。
    /// </summary>
    internal void Reset() => _hudVisible = false;
    /// <summary>
    /// HUDが読む表示用の状態を、現在の値から組み立てる。HPは今の形態の範囲だけを返す。
    /// </summary>
    /// <returns>表示用の状態</returns>
    internal BossStatusSnapshot CreateSnapshot() {

        // 下限は今の形態の区切りのHP（最後の形態だけ0）、上限は今の形態の上限。範囲の外へは出さない。
        BossHealthStages stages = _boss.Stages;
        float floor = stages.IsFinal(_boss.StageIndex) ? 0.0f : stages.Boundary(_boss.StageIndex);
        float span = stages.Ceiling(_boss.StageIndex) - floor;
        float current = _boss.Health.Current - floor;
        float healthRatio = span > 0.0f ? current / span : 0.0f;
        return new BossStatusSnapshot(_boss.Profile.DisplayName, _hudVisible, _boss.BannerRemaining, healthRatio, _boss.BarrierActive, _boss.Defense.BreakRatio, _boss.Defense.IsBroken, _boss.Clash, _boss.Cinematic ? [] : _boss.Debuffs.Snapshot()) {

            HealthCurrent = current,
            HealthMaximum = span,
            BreakCurrent = _boss.Defense.BreakGauge,
            BreakMaximum = _boss.Profile.Defense.BreakMaximum,
            ActionPrompt = _boss.ActionPrompt

        };

    }

}
