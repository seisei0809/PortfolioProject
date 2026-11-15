using System.Numerics;
using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 着地Clipの接地時刻に音と効果を通知し、床へ立って地上戦を始める。
/// </summary>
internal sealed class DragonLandingPhase : DragonFlightPhase {

    /// <summary>
    /// 着地後に回廊専用の姿勢を使うか。
    /// </summary>
    private readonly bool _perch;
    /// <summary>
    /// 今回の着地の土煙と音を通知済みか。
    /// </summary>
    private bool _touched;

    /// <summary>
    /// 待機状態へ表示する名前を取得する。
    /// </summary>
    public override string DisplayName => "Descend";
    /// <summary>
    /// 着地後の姿勢を指定する。
    /// </summary>
    /// <param name="perch">回廊専用の姿勢を使うか</param>
    internal DragonLandingPhase(bool perch) => _perch = perch;
    /// <summary>
    /// 床への接続と論理高さを揃え、表示を引き渡して着地Clipを始める。
    /// </summary>
    /// <param name="context">移動の所有者と共有データ</param>
    public override void Enter(DragonFlightContext context) {

        BossController owner = context.Owner;
        DragonLandingSettings landing = context.Settings.Landing;
        Vector3 hovering = owner.Position;
        if (context.LandingPoint is { } point) {

            context.Footing.BindFloor(point);
            Vector3 target = point.Position;
            owner.Motor.Teleport(new Vector3(target.X, context.GroundHeight + owner.FootOffset, target.Z));
            context.LandingPoint = null;

        }
        context.Footing.SelectLandingPose(_perch);
        Elapsed = 0.0f;
        _touched = false;
        Vector3 position = owner.Position;
        owner.Motor.Teleport(new Vector3(position.X, context.GroundHeight + owner.FootOffset, position.Z));
        // 論理位置を床へ移した分は、Clipの切り替えの補間と同じ秒数で表示へ反映し、体が一瞬沈むのを防ぐ。
        float blend = owner.Profile.Model.CrossfadeSeconds;
        owner.Motor.HandOffPosition(hovering - owner.Position, blend);
        owner.Animator.Play(new AnimationPlayback() { Clip = landing.LandClip, Restart = true, Loop = false, Speed = 1.0f, Crossfade = blend });
        context.TransitionPlaying = false;

    }
    /// <summary>
    /// 接地時刻に音と土煙を出し、Clipの終端で地上滞在を始める。
    /// </summary>
    /// <param name="context">移動の所有者と共有データ</param>
    /// <param name="deltaSeconds">このFrameの行動秒数</param>
    public override void Tick(DragonFlightContext context, float deltaSeconds) {

        BossController owner = context.Owner;
        DragonLandingSettings landing = context.Settings.Landing;
        Elapsed += deltaSeconds;
        if (Elapsed < landing.TouchdownTime) {

            owner.FaceTarget(landing.TurnSpeed * deltaSeconds);

        }
        else if (!_touched) {

            _touched = true;
            Vector3 feet = new(owner.Position.X, context.Footing.Floor, owner.Position.Z);
            if (landing.TouchdownEffect.Length > 0) {

                owner.Effects.Spawn(landing.TouchdownEffect, feet, Vector3.Zero, landing.TouchdownEffectScale);

            }

            if (landing.TouchdownSound.Length > 0) {

                owner.Sounds?.Play(landing.TouchdownSound, feet);

            }

        }

        if (Elapsed < landing.LandSeconds) {

            return;

        }

        context.Footing.SettleOnFloor(owner, context.Footing.Floor, context.Footing.Perched);
        context.PlayPhaseClip(owner);

    }

}
