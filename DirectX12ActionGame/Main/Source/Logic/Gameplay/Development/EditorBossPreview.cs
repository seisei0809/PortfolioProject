namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// ゲームのボスへ、調整ワールドの待機・攻撃・停止操作を接続する。
/// </summary>
internal class EditorBossPreview {
    /// <summary>
    /// 操作するゲーム側のボスを保持する。
    /// </summary>
    private readonly BossController boss;
    /// <summary>
    /// 地上で待機するときのClip名を保持する。
    /// </summary>
    private readonly string idleClip;

    /// <summary>
    /// 停止後も空中へ留める必要があるかを取得する。
    /// </summary>
    protected virtual bool IsAirborne => false;

    /// <summary>
    /// 一体のボスへ接続し、起動時から自動抽選を外す。
    /// </summary>
    /// <param name="boss">操作するボス</param>
    /// <param name="idleClip">地上で待機するときのClip名</param>
    internal EditorBossPreview(BossController boss, string idleClip) {

        this.boss = boss;
        this.idleClip = idleClip;
        SetIdle(false);

    }
    /// <summary>
    /// モデルの準備が済んだ個体を待機へ移し、HUDを表示する。
    /// </summary>
    internal virtual void Initialize() {

        boss.ChangeState(boss.IdleState);
        boss.StatusPresenter.ShowHud();

    }
    /// <summary>
    /// 通常の行動選択と手動の待機を切り替える。
    /// </summary>
    /// <param name="enabled">通常の行動選択を使うか</param>
    internal void SetAutomatic(bool enabled) {

        if (enabled) {

            boss.IdleOverride = null;

        }
        else {

            SetIdle(false);

        }

        boss.ChangeState(boss.IdleState);

    }
    /// <summary>
    /// ゲーム本来の攻撃状態から、選択した攻撃を実行する。
    /// </summary>
    /// <param name="settings">実行する攻撃の設定</param>
    internal virtual void PlayAttack(BossAttackSettings settings) {

        PrepareAttack(settings);
        boss.AttackState.Prepare(boss, settings);
        boss.ChangeState(boss.AttackState);

    }
    /// <summary>
    /// 攻撃を調整するため、開始時の接地状態に合わせて待機させる。
    /// </summary>
    /// <param name="settings">開始姿勢を定める攻撃設定</param>
    internal virtual void PrepareAttack(BossAttackSettings settings) {

        SetIdle(settings.Stance == "air");
        boss.ChangeState(boss.IdleState);

    }
    /// <summary>
    /// 残った攻撃を片付け、現在の接地状態に合う待機へ戻す。
    /// </summary>
    internal void Stop() {

        ClearEffects();
        SetIdle(IsAirborne);
        boss.ChangeState(boss.IdleState);

    }
    /// <summary>
    /// 出現中の個体で、ゲーム本来の攻撃設定の読込を検証する。
    /// </summary>
    /// <param name="profile">未保存の変更を含むProfile</param>
    internal virtual void Validate(BossProfile profile) {

        foreach (BossAttackSettings settings in profile.Attacks) {

            _ = BossAttackRegistry.Create(boss, settings);

        }

    }

    /// <summary>
    /// 共通の演出・飛び道具・攻撃判定を停止する。
    /// </summary>
    protected virtual void ClearEffects() {

        boss.ClearEncounterEffects();
        boss.Projectiles.Clear();
        boss.Strikes.Clear();

    }

    /// <summary>
    /// 指定した姿勢に合う手動待機を設定する。
    /// </summary>
    /// <param name="airborne">空中に留まるか</param>
    private void SetIdle(bool airborne) {

        boss.IdleOverride = new EditorPreviewIdleState(airborne ? boss.Profile.Model.IdleClip : idleClip, airborne);

    }

}
