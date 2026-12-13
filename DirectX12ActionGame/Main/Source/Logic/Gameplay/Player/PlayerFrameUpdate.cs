using System.Numerics;
using Seisei3DActionGame.Framework;
using Seisei3DActionGame.Rendering;
using Seisei3DActionGame.Assets;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 入力・状態・重力・表示を決まった順で1Frame進める。
/// </summary>
internal sealed class PlayerFrameUpdate {

    /// <summary>
    /// 更新順を接続する完成済み部品を保持する。
    /// </summary>
    private readonly PlayerRuntimeParts _parts;
    /// <summary>
    /// Sceneの読み込み完了を待つAssetPreloaderを保持する。Sceneにない場合はnull。
    /// </summary>
    private readonly AssetPreloader? _loader;
    /// <summary>
    /// Sceneの戦闘対象一覧を保持する。
    /// </summary>
    private readonly CombatRegistry _registry;

    /// <summary>
    /// 演出中などで入力を受け付けないかを取得または設定する。trueの間は移動・攻撃などの意図を毎Frame捨てる。
    /// </summary>
    internal bool InputLocked { get; set; }
    /// <summary>
    /// 演出の所有者がPoseと位置を更新する間、通常の行動と接地補正を休止するかを取得または設定する。
    /// </summary>
    internal bool CinematicPose { get; set; }
    /// <summary>
    /// Composition Rootで完成した部品を受け取る。
    /// </summary>
    /// <param name="parts">更新する部品の集合</param>
    internal PlayerFrameUpdate(PlayerRuntimeParts parts) {

        _parts = parts;
        var scene = parts.Actor.Scene;
        _loader = scene.GetComponents<AssetPreloader>().FirstOrDefault();
        _registry = CombatRegistry.For(scene);

    }
    /// <summary>
    /// 入力、行動、重力、表示の順序だけを調整する。
    /// </summary>
    /// <param name="deltaSeconds">実時間</param>
    /// <param name="consumeHitStop">Hit Stopを除いた行動時間の取得口</param>
    internal void Update(float deltaSeconds, Func<float, float> consumeHitStop) {

        if (!_parts.Animator.IsReady) {

            return;

        }

        if (_loader is not null ? !_loader.IsLoaded : !_parts.Presentation.TryPrepare()) {

            return;

        }

        if (_parts.Machine.Current is null) {

            _parts.Actions.ChangeState(_parts.Actor.IsAlive ? _parts.ActionContext.LocomotionState : _parts.Dead);

        }

        Vector3 forward = _parts.Camera?.Forward ?? GameMath.DirectionFromEuler(_parts.MovementReference.Transform.Rotation);
        PlayerInputSnapshot intent;
        if (InputLocked) {

            // 演出中は入力を読まず、先行入力と移動の意図を空にして待機させる。
            _parts.Input.Clear();
            _parts.Input.MoveInput = Vector3.Zero;
            intent = new PlayerInputSnapshot(Vector3.Zero, false);

        }
        else {

            intent = _parts.Input.Read(profile: _parts.Profile, airborne: _parts.Airborne,
                skillAllowedInAir: _parts.Skills.Current(_parts.Elements.Current.Id).AllowInAir, viewForward: forward,
                includeGameplayMouse: _parts.Context.Core.CursorLocked && !_parts.Context.Core.DebugUiVisible, deltaSeconds: deltaSeconds);

        }

        // ロックオンの音は、プレイヤーが自分で切り替えた時だけ鳴らす。
        // 演出で対象から外れた時・倒した時・離れて外れた時の自動の解除では鳴らさない。
        if (intent.ToggleLockOn && _parts.Actor.IsAlive) {

            LockOnTarget? previousTarget = _parts.LockOn.Target;
            _parts.LockOn.Toggle(_registry.Targets, _parts.Actor.Position, forward);
            if (!ReferenceEquals(previousTarget, _parts.LockOn.Target)) {

                _parts.Actor.Sounds?.Play("player_lock");

            }

        }
        _parts.LockOn.Validate(_parts.Actor.Position);

        _parts.Animator.TimeScale = _parts.Actor.TimeScale;
        float actionDelta = consumeHitStop(deltaSeconds * _parts.Actor.TimeScale);
        _parts.Combo.Update(actionDelta);
        _parts.Airborne.ObserveGround(_parts.Actor.Motor.IsGrounded && !_parts.Airborne.Active, actionDelta);
        if (!CinematicPose) {

            _parts.Machine.Tick(actionDelta);

        }
        _parts.Actor.Motor.GravityScale = _parts.Airborne.Active && _parts.Actor.Motor.VerticalVelocity < 0 ? _parts.Profile.Jump.FallGravityScale : 1;
        if (!CinematicPose) {

            _parts.Actor.Motor.RecoverWallPenetration();

        }
        _parts.Actor.Motor.StepVertical(actionDelta);
        // 段を上った時に見た目だけ残した高さの差を、決まった速さで0へ戻す。
        _parts.Actor.Motor.UpdatePresentation(actionDelta);
        PlayerAirState.ResolveLanding(_parts.ActionContext);

        _parts.Platform?.MoveTo(_parts.Actor.Position - Vector3.UnitY * _parts.Profile.Jump.PlatformDepth);
        _parts.Stamina.Update(deltaSeconds);
        _parts.Skills.Update(deltaSeconds, _parts.Elements.Current.Id, announce: !InputLocked);
        float[] scale = _parts.Actor.GameObject.Transform.Scale;
        // 演出の専用ポーズ中も、Clipの原点の水平の動きは毎Frame打ち消す（止めると演出に入る直前のずれが残り、
        // 演出が置き直した向きへ回って、足元を基準に撮るカットで体が横へずれて見える）。高さは演出の動きを崩さないよう保つ。
        _parts.Grounding.PreserveVerticalOffset = _parts.Airborne.Active || CinematicPose;
        _parts.Grounding.Apply(motor: _parts.Actor.Motor, footOffset: _parts.Actor.FootOffset,
            scale: new Vector3(scale[0], scale[1], scale[2]),
            displayYaw: _parts.Actor.GameObject.Transform.Rotation[1], deltaSeconds: deltaSeconds);
        _parts.Presentation.Update(deltaSeconds);

    }

}
