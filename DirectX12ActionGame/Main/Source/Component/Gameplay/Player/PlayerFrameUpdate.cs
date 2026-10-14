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
    /// Composition Rootで完成した部品を受け取る。
    /// </summary>
    /// <param name = "parts">更新する部品の集合</param>
    internal PlayerFrameUpdate(PlayerRuntimeParts parts) {

        _parts = parts;

    }
    /// <summary>
    /// 入力、行動、重力、表示の順序だけを調整する。
    /// </summary>
    /// <param name = "deltaSeconds">実時間</param>
    /// <param name = "consumeHitStop">Hit Stopを除いた行動時間の取得口</param>
    internal void Update(float deltaSeconds, Func<float, float> consumeHitStop) {

        if (!_parts.Animator.IsReady) {

            return;

        }

        AssetPreloader? loader = _parts.Actor.Scene.GetComponents<AssetPreloader>().FirstOrDefault();
        if (loader is not null ? !loader.IsLoaded : !_parts.Presentation.TryPrepare()) {

            return;

        }

        if (_parts.Machine.Current is null) {

            _parts.Actions.ChangeState(_parts.Actor.IsAlive ? _parts.ActionContext.LocomotionState : _parts.Dead);

        }

        Vector3 forward = _parts.Camera?.Forward ?? Camera.CalculateForward(_parts.MovementReference.Transform.Rotation);
        PlayerInputSnapshot intent = _parts.Input.Read(profile: _parts.Profile, airborne: _parts.Airborne, skillAllowedInAir: _parts.Skills.Current(_parts.Elements.Current.Id).AllowInAir, viewForward: forward, includeGameplayMouse: _parts.Context.Core.CursorLocked && !_parts.Context.Core.DebugUiVisible, deltaSeconds: deltaSeconds);
        if (intent.ToggleLockOn && _parts.Actor.IsAlive) {

            _parts.LockOn.Toggle(CombatRegistry.For(_parts.Actor.Scene).Targets, _parts.Actor.Position, forward);

        }

        _parts.LockOn.Validate(_parts.Actor.Position);
        if (intent.ElementId is not null && _parts.Machine.Current?.IsSkill != true && _parts.Actor.IsAlive) {

            _parts.Elements.Set(intent.ElementId);

        }

        _parts.Animator.TimeScale = _parts.Actor.TimeScale;
        float actionDelta = consumeHitStop(deltaSeconds * _parts.Actor.TimeScale);
        _parts.Combo.Update(actionDelta);
        _parts.Airborne.ObserveGround(_parts.Actor.Motor.IsGrounded && !_parts.Airborne.Active, actionDelta);
        _parts.Machine.Tick(actionDelta);
        _parts.Actor.Motor.GravityScale = _parts.Airborne.Active && _parts.Actor.Motor.VerticalVelocity < 0 ? _parts.Profile.Jump.FallGravityScale : 1;
        _parts.Actor.Motor.StepVertical(actionDelta);
        PlayerAirState airState = _parts.ActionContext.AirState;
        if (_parts.Actor.Motor.IsGrounded && _parts.Airborne.Active && !_parts.Airborne.PlatformActive && !(_parts.Machine.Current == airState && airState.TakeoffPending)) {

            _parts.Airborne.Reset();
            if (_parts.Machine.Current == airState) {

                airState.PrepareLanding();
                _parts.Actions.ChangeState(airState);

            }

        }

        _parts.Platform?.MoveTo(_parts.Actor.Position - Vector3.UnitY * _parts.Profile.Jump.PlatformDepth);
        _parts.JustDodge.Update(deltaSeconds);
        _parts.Stamina.Update(deltaSeconds);
        _parts.Skills.Update(deltaSeconds);
        float[] scale = _parts.Actor.GameObject.Transform.Scale;
        _parts.Grounding.PreserveVerticalOffset = _parts.Airborne.Active;
        _parts.Grounding.Apply(motor: _parts.Actor.Motor, footOffset: _parts.Actor.FootOffset, scale: new Vector3(scale[0], scale[1], scale[2]), displayYaw: _parts.Actor.GameObject.Transform.Rotation[1], deltaSeconds: deltaSeconds);
        _parts.Presentation.Update(deltaSeconds);

    }

}
