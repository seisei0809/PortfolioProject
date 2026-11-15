using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 区切りの演出が借りる操作・表示・構図を接続し、終了時に元へ戻す。
/// </summary>
internal sealed class OrcPhaseBreakContext {

    /// <summary>
    /// 演出の間だけ非表示にするボスの描画状態。
    /// </summary>
    private bool _bodyHidden;
    /// <summary>
    /// 演出の前の両Actorの押し合い設定。未変更ならnull。
    /// </summary>
    private (bool Player, bool Boss)? _savedSeparation;
    /// <summary>
    /// 構えから命中までを撮る構図。操作を止めた時に作り、終了時に解除する。
    /// </summary>
    private PhaseBreakCameraShot? _shot;

    /// <summary>
    /// 同じGameObjectで区切りの演出を所有するオーク。
    /// </summary>
    internal OrcBossController Owner { get; }
    /// <summary>
    /// 接近・跳躍・命中・構図に使う設定。
    /// </summary>
    internal OrcPhaseBreakSettings Settings => Owner.Encounter.PhaseBreak;
    /// <summary>
    /// 膝つき終了時に固定する踏み切り点と、そこへの接近。
    /// </summary>
    internal PhaseBreakApproach Approach { get; } = new();
    /// <summary>
    /// Nativeの評価後の頭の位置に操作案内を置く部品。
    /// </summary>
    internal PhaseBreakPrompt Prompt { get; }
    /// <summary>
    /// 命中をまたいで同じ時計で進む跳躍と妖精の飛行。
    /// </summary>
    internal PhaseBreakUppercut Uppercut { get; }
    /// <summary>
    /// 命中後に置く間の秒数。演出の開始時に確定する。
    /// </summary>
    internal float RecoilSeconds { get; }
    /// <summary>
    /// ボスを隠す構図の間だけ、オーラの表示も止める。
    /// </summary>
    internal BossAuraMode AuraMode => _bodyHidden ? BossAuraMode.Hidden : BossAuraMode.Follow;

    /// <summary>
    /// 対象Actorと操作案内を接続し、区切りごとに独立した跳躍の状態を作る。
    /// </summary>
    /// <param name="owner">演出を所有するオーク</param>
    internal OrcPhaseBreakContext(OrcBossController owner) {

        Owner = owner;
        RecoilSeconds = Settings.RecoilSeconds;
        Camera camera = owner.Scene.GetComponents<Camera>().FirstOrDefault()
            ?? throw new InvalidOperationException("OrcPhaseBreakStateにはシーン内のCameraが必要です。");
        Prompt = new PhaseBreakPrompt(camera, Settings.PromptHeight);
        Uppercut = new PhaseBreakUppercut(this);

    }
    /// <summary>
    /// 操作とActorの押し合いを止め、構えの構図を始める。
    /// </summary>
    internal void BeginReady() {

        OrcBossController owner = Owner;
        OrcPhaseBreakSettings settings = owner.Encounter.PhaseBreak;
        owner.ActionPrompt = null;
        owner.Player.SetControlLocked(true);
        owner.Player.ExternallyInvulnerable = true;
        owner.Player.SetCinematicPose(true);
        owner.Player.SetExpressionOverride(settings.CrouchExpression);
        owner.Player.PlayPose(settings.ReadyClip);
        Approach.Begin(owner);
        _shot = new PhaseBreakCameraShot(owner, settings);
        owner.CameraRig?.SetDirector(_shot);
        // 溜めの構図はボスの体の中へ入ることがあるため、構えの間だけボスを隠す。
        SetBodyHidden(owner, settings.Camera.CrouchHideBoss == true);
        // 到着点はボスの体の内側になるため、演出の間だけ体の押し合いを止める。
        SuspendBodySeparation(owner);
        Uppercut.Prepare();

    }
    /// <summary>
    /// ボスを再表示し、右拳の光とアッパーを始める。
    /// </summary>
    internal void BeginUppercut() {

        OrcBossController owner = Owner;
        OrcPhaseBreakSettings settings = owner.Encounter.PhaseBreak;
        owner.Player.PlayPose(settings.PlayerClip);
        owner.Player.SetCinematicPaused(false);
        _shot?.Takeoff();
        // 打ち上げの構図へ切り替える瞬間に、ボスの描画とオーラを戻す。
        SetBodyHidden(owner, false);
        Uppercut.Begin();

    }
    /// <summary>
    /// 命中の構図へ切り替える。
    /// </summary>
    internal void ShowImpact() => _shot?.Impact();
    /// <summary>
    /// 中断と完了の両方で、操作・押し合い・表示・構図を元へ戻す。
    /// </summary>
    internal void Restore() {

        OrcBossController owner = Owner;
        owner.Timeline.Stop();
        Uppercut.StopPresentation();
        owner.World?.Release(BossTimeLayers.PhaseBreakImpact);
        owner.ActionPrompt = null;
        owner.ScriptedInvulnerable = false;
        owner.Player.SetCinematicPose(false);
        owner.Player.SetExpressionOverride(null);
        owner.Player.SetControlLocked(false);
        owner.Player.ExternallyInvulnerable = false;
        RestoreBodySeparation(owner);
        SetBodyHidden(owner, false);
        owner.ReleaseCameraDirector();
        _shot = null;
        Uppercut.StopFlight();

    }
    /// <summary>
    /// ボスの描画を消す・戻す。描画だけを切り替え、Animation・判定・Effectの更新は続ける。オーラは描画の状態に合わせて出し入れする。
    /// </summary>
    /// <param name="owner">ボス</param>
    /// <param name="hidden">描画を消すならtrue</param>
    private void SetBodyHidden(OrcBossController owner, bool hidden) {

        if (_bodyHidden == hidden) {

            return;

        }

        _bodyHidden = hidden;
        owner.SetBodyRendering(!hidden);

    }
    /// <summary>
    /// 演出の間だけ止めたBody Separationを、Playerとボスそれぞれへ元の値のまま戻す。
    /// </summary>
    /// <param name="owner">ボス</param>
    private void RestoreBodySeparation(OrcBossController owner) {

        if (_savedSeparation is not { } saved) {

            return;

        }

        owner.Target.BodySeparationEnabled = saved.Player;
        owner.BodySeparationEnabled = saved.Boss;
        _savedSeparation = null;

    }
    /// <summary>
    /// 到着点はボスの体の内側になるため、PlayerとボスのBody Separationを止め、元の値を覚えておく。
    /// </summary>
    /// <param name="owner">ボス</param>
    private void SuspendBodySeparation(OrcBossController owner) {

        _savedSeparation = (owner.Target.BodySeparationEnabled, owner.BodySeparationEnabled);
        owner.Target.BodySeparationEnabled = false;
        owner.BodySeparationEnabled = false;

    }

}
