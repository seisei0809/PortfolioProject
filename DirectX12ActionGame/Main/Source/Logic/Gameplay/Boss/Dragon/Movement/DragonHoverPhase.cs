using System.Numerics;
using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// その場で高さと周回半径へ寄せ、攻撃回数と待機時間から次の行き先を選ぶ。
/// </summary>
internal sealed class DragonHoverPhase : DragonFlightPhase {

    /// <summary>
    /// このホバーで攻撃を待てる残り秒数。
    /// </summary>
    private float _hoverRemaining;
    /// <summary>
    /// このホバーで開始した攻撃の回数。
    /// </summary>
    private int _hoverAttacks;
    /// <summary>
    /// 高さと半径を寄せる速度（m/秒）。ホバーの開始時に0へ戻す。
    /// </summary>
    private (float Height, float Radius) _hoverVelocity;
    /// <summary>
    /// このホバーで留まる周回半径。開始時に近い方へ決め、相手が回廊の境目を行き来しても変えない。
    /// </summary>
    private float _radius;

    /// <summary>
    /// 待機状態へ表示する名前を取得する。
    /// </summary>
    public override string DisplayName => "Hover";
    /// <summary>
    /// 拘束中もホバー自体はその場で維持する。
    /// </summary>
    internal override bool RestartsWhenUnsupported => false;
    /// <summary>
    /// 寄せる速度と今回の待機時間・攻撃回数を初期化する。
    /// </summary>
    /// <param name="context">移動の所有者と共有データ</param>
    public override void Enter(DragonFlightContext context) {

        _hoverVelocity = default;
        _hoverRemaining = context.Settings.HoverSeconds;
        _hoverAttacks = 0;
        _radius = context.NearestOrbitRadius(context.Radius(context.Owner.Position));

    }
    /// <summary>
    /// 高さと半径を寄せ、攻撃回数か待機時間の上限で次の行き先を選ぶ。
    /// </summary>
    /// <param name="context">移動の所有者と共有データ</param>
    /// <param name="deltaSeconds">このFrameの行動秒数</param>
    public override void Tick(DragonFlightContext context, float deltaSeconds) {

        BossController owner = context.Owner;
        Vector3 position = owner.Position;
        // 高さと半径は、動き始めと止まり際で速度が急に変わらないように寄せる。
        float y = GameMath.SmoothDamp(position.Y, context.Settings.OrbitHeight, ref _hoverVelocity.Height,
            context.Settings.HoverSettleSeconds, deltaSeconds, context.Settings.ClimbSpeed);
        Vector2 center = context.Center();
        Vector2 offset = new Vector2(position.X, position.Z) - center;
        if (offset.LengthSquared() > 1.0e-4f) {

            float radius = GameMath.SmoothDamp(offset.Length(), _radius, ref _hoverVelocity.Radius,
                context.Settings.HoverSettleSeconds, deltaSeconds, context.Settings.ClimbSpeed);
            offset = Vector2.Normalize(offset) * radius;
            position = new Vector3(center.X + offset.X, position.Y, center.Y + offset.Y);

        }

        owner.Motor.Teleport(new Vector3(position.X, y + owner.FootOffset, position.Z));
        owner.FaceTarget(context.Settings.HoverTurnSpeed * deltaSeconds);
        _hoverRemaining -= deltaSeconds;
        if (_hoverAttacks < context.Settings.HoverAttacks && _hoverRemaining > 0.0f) {

            return;

        }

        ++context.HoversSinceGround;
        DragonPerchSettings perch = context.Settings.Perch;
        bool canLand = context.HoversSinceGround >= context.Settings.Landing.MinimumHovers && context.Random.NextSingle() < context.Settings.Landing.Chance;
        context.LandingPoint = canLand ? context.Footing.FindLanding(owner, owner.Target.Position, context.Settings.Landing.Radius) : null;
        if (context.LandingPoint is { } point) {

            // 回廊でも通常の地上戦を使う。専用の火球姿勢をとるかはPerchの条件で決める。
            bool perchPose = point.Lane == perch.Lane && owner.StageIndex >= perch.MinimumStage && context.Random.NextSingle() < perch.Chance;
            context.BeginLanding(owner, point, perchPose);

        }
        else if (context.Random.NextSingle() < context.Settings.MoveChance) {

            context.StartDash(owner, context.ChooseDestination(owner), context.Settings.OrbitHeight, DragonFlightArrival.None);

        }
        else {

            // 動かずにその場でもう一度ホバーして攻撃を続ける。
            context.Change(new DragonHoverPhase());

        }

    }

    /// <summary>
    /// 高さが落ち着き、半径へ寄り切ったかホバーを始めてから十分に経っていて、攻撃回数が残っているかを返す。
    /// </summary>
    /// <param name="context">移動の所有者と共有データ</param>
    /// <returns>攻撃を開始できるか</returns>
    internal override bool ReadyToAttack(DragonFlightContext context) => _hoverAttacks < context.Settings.HoverAttacks
        && MathF.Abs(context.Owner.Position.Y - context.Settings.OrbitHeight) <= context.Settings.ArriveTolerance
        && (MathF.Abs(context.Radius(context.Owner.Position) - _radius) <= context.Settings.ArriveTolerance * 4.0f
        || context.Settings.HoverSeconds - _hoverRemaining >= context.Settings.HoverAttackDelay);
    /// <summary>
    /// このホバーで攻撃を始めた回数を増やす。
    /// </summary>
    /// <param name="context">移動の所有者と共有データ</param>
    internal override void OnAttackStarted(DragonFlightContext context) => ++_hoverAttacks;

}
