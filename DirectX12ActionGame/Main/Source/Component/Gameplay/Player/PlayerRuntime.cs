namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 完成した部品の所有と再戦・停止・破棄を接続する。
/// </summary>
internal sealed class PlayerRuntime : IDisposable {

    /// <summary>
    /// 構築済みの部品と所有関係を保持する。
    /// </summary>
    private readonly PlayerRuntimeParts _parts;
    /// <summary>
    /// Frameの更新順を調整する部品を保持する。
    /// </summary>
    private readonly PlayerFrameUpdate _frames;
    /// <summary>
    /// 被弾・回避成立のState遷移を調整する部品を保持する。
    /// </summary>
    private readonly PlayerDamageResponse _damage;

    /// <summary>
    /// 表示窓口を取得する。
    /// </summary>
    internal PlayerStatusPresenter Status => _parts.Status;
    /// <summary>
    /// Animationを操作できるかを取得する。
    /// </summary>
    internal bool IsReady => _parts.Animator.IsReady;
    /// <summary>
    /// 現在の行動名を取得する。
    /// </summary>
    internal string StateName => _parts.Machine.Current?.DisplayName ?? _parts.Profile.States[nameof(PlayerLocomotionState)].DisplayName;
    /// <summary>
    /// 現在の属性IDを取得する。
    /// </summary>
    internal string Element => _parts.Elements.Current.Id;
    /// <summary>
    /// 無敵時間窓の中かを取得する。
    /// </summary>
    internal bool Invulnerable => _parts.Timeline.Active(TimelineWindowType.Invincible)is not null;
    /// <summary>
    /// ジャスト回避のHUD表示時間を取得する。
    /// </summary>
    internal float JustDodgeDisplayRemaining => _parts.JustDodge.DisplayRemaining;

    /// <summary>
    /// 行動を終了し、所有する表示Resourceを解放する。
    /// </summary>
    public void Dispose() {

        _parts.Machine.Stop();
        _parts.Actions.EndAirPlatform();
        _parts.JustDodge.Reset();
        _parts.Presentation.Dispose();
        _parts.Skills.CancelJustDodgeBonuses();

    }

    /// <summary>
    /// 更新部品へこのFrameの実時間とHit Stopを渡す。
    /// </summary>
    /// <param name = "deltaSeconds">実時間の秒数</param>
    /// <param name = "consumeHitStop">Hit Stopを差し引く関数</param>
    internal void Update(float deltaSeconds, Func<float, float> consumeHitStop) => _frames.Update(deltaSeconds, consumeHitStop);
    /// <summary>
    /// 描画直前の表示同期を行う。
    /// </summary>
    internal void Render() => _parts.Presentation.Render();
    /// <summary>
    /// 状態と一時表示を解除する。
    /// </summary>
    internal void ClearPresentation() {

        _parts.Skills.CancelJustDodgeBonuses();
        _parts.JustDodge.Reset();
        _parts.Presentation.Clear();

    }
    /// <summary>
    /// 受けたDamageを被弾応答へ渡す。
    /// </summary>
    /// <param name = "damage">受けたDamage</param>
    internal void OnDamaged(DamageInfo damage) => _damage.OnDamaged(damage);
    /// <summary>
    /// 回避した攻撃者を被弾応答へ渡す。
    /// </summary>
    /// <param name = "attacker">回避した相手</param>
    internal void OnAttackEvaded(Character attacker) => _damage.OnAttackEvaded(attacker);
    /// <summary>
    /// Hit Stopに合わせてClipを一時停止する。
    /// </summary>
    /// <param name = "stopped">停止中か</param>
    internal void SetPaused(bool stopped) => _parts.Animator.SetPaused(stopped);
    /// <summary>
    /// 再戦で操作と行動の履歴を戻す。
    /// </summary>
    internal void Reset() {

        ClearPresentation();
        _parts.Machine.Stop();
        _parts.Input.Clear();
        _parts.Combo.Reset();
        _parts.Airborne.Reset();
        _parts.Actions.EndAirPlatform();
        _parts.Grounding.Reset();
        _parts.LockOn.Clear();
        _parts.Animator.Reset();
        _parts.Skills.Reset();
        _parts.Stamina.Refill();
        _parts.Timeline.Stop();
        if (IsReady) {

            _parts.Actions.EnterLocomotion();

        }

    }
    /// <summary>
    /// 完成した部品を受け取り、更新と被弾の窓口を組み立てる。
    /// </summary>
    /// <param name = "parts">Composition Rootで完成した部品</param>
    internal PlayerRuntime(PlayerRuntimeParts parts) {

        _parts = parts;
        _frames = new(parts);
        _damage = new(parts);

    }

}

