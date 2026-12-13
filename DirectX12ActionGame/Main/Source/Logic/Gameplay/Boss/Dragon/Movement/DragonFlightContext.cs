using System.Numerics;
using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 移動段階を状態機械で切り替え、床・周回の基準・地上滞在の攻撃回数を共有する。
/// </summary>
internal sealed class DragonFlightContext {

    /// <summary>
    /// 同じLocomotionを生成したドラゴン。状態の切り替えで対象は変わらない。
    /// </summary>
    private readonly DragonBossController _owner;
    /// <summary>
    /// 周回先と地上の攻撃回数を選ぶ乱数。
    /// </summary>
    private readonly Random _random;
    /// <summary>
    /// 現在の移動段階を所有し、ExitからEnterの順で切り替える。
    /// </summary>
    private readonly StateMachine<DragonFlightContext> _machine;
    /// <summary>
    /// 直前のFrameで位置拘束により移動を止めていたかを保持する。解けた時に段階へ再開を通知する。
    /// </summary>
    private bool _heldByRestriction;

    /// <summary>
    /// 周回・離着陸・地上姿勢の設定。
    /// </summary>
    internal DragonFlightSettings Settings { get; }
    /// <summary>
    /// 攻撃と通常移動で共有する床への接続。
    /// </summary>
    internal DragonFooting Footing { get; }
    /// <summary>
    /// 初回の待機へ入った後だけtrue。再戦でfalseへ戻す。
    /// </summary>
    internal bool Started { get; set; }
    /// <summary>
    /// 前の地上滞在を終えてから選んだホバーの回数。
    /// </summary>
    internal int HoversSinceGround { get; set; }
    /// <summary>
    /// 今回の地上滞在で残っている攻撃回数。足踏みや小跳びへ移っても維持する。
    /// </summary>
    internal int GroundAttacksLeft { get; set; }
    /// <summary>
    /// 地上で攻撃を待っている秒数。攻撃開始か新しい接地で0へ戻す。
    /// </summary>
    internal float GroundIdle { get; set; }
    /// <summary>
    /// 直前の足踏みの回転方向。真後ろ付近で左右が切り替わるのを防ぐ。
    /// </summary>
    internal float TurnSide { get; set; }
    /// <summary>
    /// 足踏みの最中か、足踏みを終えてからの秒数を取得する。一回転する攻撃の向きと足踏みの向きを合わせるために使う。
    /// </summary>
    internal (bool Turning, float SinceEnded) LastTurn { get; private set; } = (false, float.PositiveInfinity);
    /// <summary>
    /// 段階の始めのClipを一度だけ再生しているか。
    /// </summary>
    internal bool TransitionPlaying { get; set; }
    /// <summary>
    /// 飛び移りから着地開始まで共有する、動く床に結び付いた点。
    /// </summary>
    internal DragonFloorPoint? LandingPoint { get; set; }
    /// <summary>
    /// 現在のTickで間合いを詰める動きを始めてよいかを取得する。
    /// </summary>
    internal bool Reposition { get; private set; }
    /// <summary>
    /// 段階が使うドラゴンを取得する。
    /// </summary>
    internal DragonBossController Owner => _owner;
    /// <summary>
    /// 行き先と攻撃回数を選ぶ乱数を取得する。
    /// </summary>
    internal Random Random => _random;
    /// <summary>
    /// この状態機械へはDragonFlightPhaseだけを渡すため、固有の問い合わせを同じ基底で受け取る。
    /// </summary>
    internal DragonFlightPhase Phase => (DragonFlightPhase)(_machine.Current ?? throw new InvalidOperationException("ドラゴンの移動段階がありません。"));
    /// <summary>
    /// 床上の論理位置の高さ（m）を取得する。
    /// </summary>
    internal float GroundHeight => Footing.Floor + Footing.StandOffset;
    /// <summary>
    /// 攻撃候補と照合する今の姿勢を取得する。拘束で床から引き離されている間は、段階に関係なく空中の姿勢にする。
    /// </summary>
    internal string Stance => Owner.Motor.IsMovementRestricted && !Footing.OnFloor ? DragonFlightLocomotion.AirStance : Phase.Stance(this);
    /// <summary>
    /// 着地Clipの開始位置から立ち位置までの高さ（m）を取得する。
    /// </summary>
    internal float LandDrop => Settings.Landing.LandDrop * Footing.ModelScale;
    /// <summary>
    /// 所有者・設定・乱数を固定し、初期のホバーと床の通知を接続する。
    /// </summary>
    /// <param name="owner">移動するドラゴン</param>
    /// <param name="settings">移動の設定</param>
    /// <param name="random">行き先と攻撃回数を選ぶ乱数</param>
    internal DragonFlightContext(DragonBossController owner, DragonFlightSettings settings, Random random) {

        _owner = owner;
        _random = random;
        Settings = settings;
        Footing = new DragonFooting(settings, owner.LandingChecker);
        Footing.Settled += OnSettled;
        Footing.Leaving += OnLeaving;
        _machine = new StateMachine<DragonFlightContext>(this);
        Change(new DragonHoverPhase());

    }
    /// <summary>
    /// 移動段階を切り替え、床に留まる動きかを足場へ反映する。
    /// </summary>
    /// <param name="phase">次に実行する段階</param>
    internal void Change(DragonFlightPhase phase) {

        Footing.SetGrounded(phase.OnFloor);
        _machine.Change(phase);

    }
    /// <summary>
    /// 足踏みや小跳びの後、同じ地上滞在の立ち姿へ戻す。
    /// </summary>
    /// <param name="elapsed">直前の動作の経過秒数</param>
    internal void ReturnToFloor(float elapsed) => Change(Footing.Perched ? new DragonPerchPhase(elapsed) : new DragonGroundPhase(elapsed));
    /// <summary>
    /// 移動できる状態かを検査してから、現在の段階だけを更新する。
    /// </summary>
    /// <param name="deltaSeconds">このFrameの行動秒数</param>
    /// <param name="reposition">間合いを詰める動きを始めてよいか</param>
    internal void Tick(float deltaSeconds, bool reposition) {

        if (deltaSeconds <= 0.0f || !Started) {

            return;

        }
        if (!LastTurn.Turning) {

            LastTurn = (false, LastTurn.SinceEnded + deltaSeconds);

        }
        if (Owner.Motor.IsMovementRestricted) {

            if (Phase.RestartsWhenUnsupported && (!Footing.OnFloor || !Footing.HasGroundSupport(Owner, Footing.Floor))) {

                Footing.LeaveFloor(Owner);
                PlayPhaseClip(Owner);

            }
            _heldByRestriction = true;
            // 段階は止めたまま、その場で撃つ攻撃の向きを相手へ合わせる。位置は拘束側が決める。
            Vector3 toTarget = GameMath.Flat(Owner.Target.Position - Owner.Position);
            if (toTarget.LengthSquared() > 1.0e-4f) {

                Owner.Motor.Face(toTarget, Settings.HoverTurnSpeed * deltaSeconds);

            }
            return;

        }
        if (_heldByRestriction) {

            _heldByRestriction = false;
            Phase.ResumeAfterHold(this);

        }
        if (!Footing.Perched && Phase.FollowsTargetFloor && TargetOutsideFloor(Owner)) {

            Phase.StopFacing(this);
            Change(new DragonTakeOffPhase());
            return;

        }
        if (TransitionPlaying && Owner.Animator.IsFinished) {

            PlayPhaseClip(Owner);

        }
        Reposition = reposition;
        _machine.Tick(deltaSeconds);

    }
    /// <summary>
    /// 再戦の初期状態へ戻し、次の待機で現在地からホバーを始め直す。
    /// </summary>
    internal void Reset() {

        Started = false;
        HoversSinceGround = 0;
        TransitionPlaying = false;
        Footing.Reset();
        TurnSide = 0.0f;
        LastTurn = (false, float.PositiveInfinity);
        Change(new DragonHoverPhase());

    }
    /// <summary>
    /// 回廊に接続している間、位置と正面、進行中の経路を足場と一緒に回す。
    /// </summary>
    /// <param name="owner">運ぶボス</param>
    /// <param name="deltaSeconds">行動秒数。足場の回転には実時間を使う</param>
    internal void Carry(BossController owner, float deltaSeconds) {

        if (Footing.Lane < 0 || owner.RealDelta <= 0.0f || owner.Cinematic || owner.Motor.IsMovementRestricted) {

            return;

        }

        Footing.ResolvePlatform(owner);
        if (Footing.Platform is null) {

            return;

        }

        // RotatingPlatform（CharacterMotor.CarryAround）と同じ向きで、中心のまわりに水平の位置と正面を回す。
        float radians = GameMath.DegreesToRadians(Footing.Platform.DegreesPerSecond * owner.RealDelta);
        float cosine = MathF.Cos(radians);
        float sine = MathF.Sin(radians);
        Vector3 pivot = Footing.Platform.GameObject.Transform.GetPosition();
        Vector3 offset = GameMath.Flat(owner.Position - pivot);
        Vector3 rotated = new(offset.X * cosine + offset.Z * sine, 0.0f, -offset.X * sine + offset.Z * cosine);
        Vector3 forward = owner.Forward;
        Vector3 facing = new(forward.X * cosine + forward.Z * sine, 0.0f, -forward.X * sine + forward.Z * cosine);
        owner.Motor.Teleport(new Vector3(pivot.X + rotated.X, owner.Position.Y, pivot.Z + rotated.Z) + Vector3.UnitY * owner.FootOffset);
        Phase.Carry(this, pivot, radians, facing);

    }
    /// <summary>
    /// 経路と着地方法から、飛び移りの段階を開始する。
    /// </summary>
    /// <param name="owner">移動するボス</param>
    /// <param name="destination">角度差（ラジアン）と半径（m）</param>
    /// <param name="height">移動先の高さ（m）</param>
    /// <param name="arrival">移動後の着地方法</param>
    internal void StartDash(BossController owner, (float Turn, float Radius) destination, float height,
        DragonFlightArrival arrival) => Change(new DragonDashPhase(destination, height, arrival));
    /// <summary>
    /// 飛び移りの終了位置から、着地Clipの段階を始める。
    /// </summary>
    /// <param name="owner">着地するボス</param>
    /// <param name="perch">回廊専用の姿勢を使うか</param>
    internal void StartLand(BossController owner, bool perch) => Change(new DragonLandingPhase(perch));
    /// <summary>
    /// 次の行き先を選ぶ。確率でプレイヤーの近く（周回の円の上で、プレイヤーの方向の少し横）、外れたら円の上の今の位置から少し離れた角度へ移る。
    /// </summary>
    /// <param name="owner">ボス</param>
    /// <returns>中心から見た角度の差（ラジアン）・半径</returns>
    internal (float Turn, float Radius) ChooseDestination(BossController owner) {

        Vector2 center = Center();
        Vector2 self = new Vector2(owner.Position.X, owner.Position.Z) - center;
        float selfAngle = MathF.Atan2(self.Y, self.X);
        if (Random.NextSingle() < Settings.ApproachChance) {

            Vector2 player = new Vector2(owner.Target.Position.X, owner.Target.Position.Z) - center;
            float side = Random.Next(2) == 0 ? -1.0f : 1.0f;
            float targetAngle = MathF.Atan2(player.Y, player.X) + GameMath.DegreesToRadians(Settings.ApproachAngle) * side;
            float limit = GameMath.DegreesToRadians(Settings.MaxMoveDegrees);
            return (Math.Clamp(WrapAngle(targetAngle - selfAngle), -limit, limit), HoverRadius(owner));

        }

        float degrees = float.Lerp(Settings.RoamMinDegrees, Settings.RoamMaxDegrees, Random.NextSingle());
        float sign = Random.Next(2) == 0 ? -1.0f : 1.0f;
        return (GameMath.DegreesToRadians(degrees) * sign, HoverRadius(owner));

    }
    /// <summary>
    /// 相手が外の回廊にいる場合だけ外周へ出し、中央・内側では遠くへ逃げない周回半径を返す。
    /// </summary>
    /// <param name="owner">相手の位置を読むボス</param>
    /// <returns>今回のホバーと飛び移りに使う半径</returns>
    internal float HoverRadius(BossController owner) => Settings.OuterOrbitRadius > 0.0f && Radius(owner.Target.Position) >= Settings.Lanes.Lanes[^1].Inner
        ? Settings.OuterOrbitRadius : Settings.OrbitRadius;
    /// <summary>
    /// 床の上（地上・回廊・足踏みの終わり）で攻撃を始められるかを返す。地上では相手が別の床にいれば攻撃しない。
    /// </summary>
    /// <returns>攻撃回数が残っていて、床から相手へ攻撃できるか</returns>
    internal bool CanAttackOnFloor() => GroundAttacksLeft > 0 && CanAttackFromFloor(Owner) && (Footing.Perched || !TargetOutsideFloor(Owner));
    /// <summary>
    /// 床の上で始めた攻撃を数え、攻撃を待つ時間を0へ戻す。
    /// </summary>
    internal void CountFloorAttack() {

        --GroundAttacksLeft;
        GroundIdle = 0.0f;

    }
    /// <summary>
    /// 足踏みの開始と終了を記録する。
    /// </summary>
    /// <param name="turning">足踏みを始めた時はtrue、終えた時はfalse</param>
    internal void MarkTurn(bool turning) => LastTurn = (turning, 0.0f);
    /// <summary>
    /// 直前の足踏みと逆向きに一回転する攻撃で、足踏みの前の向きへ戻って見えるかを返す。
    /// </summary>
    /// <param name="attack">候補の攻撃</param>
    /// <returns>足踏みの最中か直後で、回る向きが足踏みと逆ならtrue</returns>
    internal bool SpinsAgainstTurn(BossAttackSettings attack) {

        DragonLandingSettings landing = Settings.Landing;
        return attack.Id == landing.SpinAttack && TurnSide == -landing.SpinSide
            && (LastTurn.Turning || LastTurn.SinceEnded < landing.SpinAfterTurnSeconds);

    }
    /// <summary>
    /// 内側と外周の周回半径のうち、指定した半径に近い方を返す。
    /// </summary>
    /// <param name="radius">中心からの今の半径</param>
    /// <returns>近い方の周回半径</returns>
    internal float NearestOrbitRadius(float radius) => Settings.OuterOrbitRadius > 0.0f
        && MathF.Abs(radius - Settings.OuterOrbitRadius) < MathF.Abs(radius - Settings.OrbitRadius) ? Settings.OuterOrbitRadius : Settings.OrbitRadius;
    /// <summary>
    /// 回廊が回る中心を返す。
    /// </summary>
    /// <returns>中心のXとZ</returns>
    internal Vector2 Center() => new(Settings.Lanes.Center[0], Settings.Lanes.Center[1]);
    /// <summary>
    /// 相手が今立っている床と別の床へ移ったかを、環境の中心からの距離で調べる。
    /// </summary>
    /// <param name="owner">追跡するボス</param>
    /// <returns>相手が別の床にいる場合はtrue</returns>
    internal bool TargetOutsideFloor(BossController owner) => Footing.RegionAt(owner.Target.Position) != Footing.Lane;
    /// <summary>
    /// 中心から見た角度・半径・高さのWorld位置を返す。
    /// </summary>
    /// <param name="angle">中心から見た角度（ラジアン、+Xから+Zへ）</param>
    /// <param name="radius">中心からの水平距離（m）</param>
    /// <param name="height">高さ（m）</param>
    /// <returns>World位置</returns>
    internal Vector3 Polar(float angle, float radius, float height) {

        Vector2 center = Center();
        return new Vector3(center.X + MathF.Cos(angle) * radius, height, center.Y + MathF.Sin(angle) * radius);

    }
    /// <summary>
    /// 中心からの水平距離を返す。
    /// </summary>
    /// <param name="position">World位置</param>
    /// <returns>水平距離（m）</returns>
    internal float Radius(Vector3 position) => Vector2.Distance(new Vector2(position.X, position.Z), Center());
    /// <summary>
    /// 水平の正面fromから見たtoの向きの角度（度）を返す。符号はY軸回転と揃え、Rotateへ同じ値を渡すとその方向へ回る。
    /// </summary>
    /// <param name="from">基準の正面</param>
    /// <param name="to">向きたい方向</param>
    /// <returns>角度（度）</returns>
    internal static float SignedAngle(Vector3 from, Vector3 to) {

        Vector3 a = GameMath.Flat(from);
        Vector3 b = GameMath.Flat(to);
        return GameMath.RadiansToDegrees(MathF.Atan2(Vector3.Cross(a, b).Y, Vector3.Dot(a, b)));

    }
    /// <summary>
    /// 真後ろ付近では直前の旋回側を優先し、左右の選択が細かく入れ替わるのを防ぐ。
    /// </summary>
    /// <param name="from">基準の正面</param>
    /// <param name="to">相手への方向</param>
    /// <returns>旋回側を維持した角度差</returns>
    internal float TurnAngle(Vector3 from, Vector3 to) {

        float signed = SignedAngle(from, to);
        if (TurnSide != 0.0f && MathF.Abs(signed) >= 180.0f - Settings.Landing.TurnHysteresis && MathF.Sign(signed) != TurnSide) {

            signed += TurnSide * 360.0f;

        }

        return signed;

    }
    /// <summary>
    /// 水平の向きを、SignedAngleと同じ向きの角度だけ回す。
    /// </summary>
    /// <param name="direction">回す向き</param>
    /// <param name="degrees">角度（度）</param>
    /// <returns>回した向き</returns>
    internal static Vector3 Rotate(Vector3 direction, float degrees) =>
        Vector3.Transform(GameMath.Flat(direction), Quaternion.CreateFromAxisAngle(Vector3.UnitY, GameMath.DegreesToRadians(degrees)));
    /// <summary>
    /// 角度の差を-π〜πへ収める。
    /// </summary>
    /// <param name="angle">角度（ラジアン）</param>
    /// <returns>-π〜πの角度</returns>
    internal static float WrapAngle(float angle) {

        angle %= MathF.Tau;
        return angle > MathF.PI ? angle - MathF.Tau : angle < -MathF.PI ? angle + MathF.Tau : angle;

    }
    /// <summary>
    /// 地上攻撃に必要な高さを保っているかを調べ、拘束中は実際の足場も確かめる。
    /// </summary>
    /// <param name="owner">攻撃を始めるボス</param>
    /// <returns>地上攻撃を開始できる場合はtrue</returns>
    internal bool CanAttackFromFloor(BossController owner) => owner.Motor.IsMovementRestricted
        ? Footing.HasGroundSupport(owner, Footing.Floor) : MathF.Abs(owner.Position.Y - GroundHeight) <= Settings.ArriveTolerance;
    /// <summary>
    /// 攻撃を伴わずに着地点の上へ飛び移り、既存の通常着地へつなぐ。
    /// </summary>
    /// <param name="owner">着地するボス</param>
    /// <param name="point">回転する床に結び付けた着地点</param>
    /// <param name="perch">着地後に専用の火球姿勢へ入る場合はtrue</param>
    internal void BeginLanding(BossController owner, DragonFloorPoint point, bool perch = false) {

        LandingPoint = point;
        Footing.SetLandingHeight(point.Height);
        Vector3 center = new(Center().X, 0.0f, Center().Y);
        Vector3 offset = point.Position - center;
        Vector3 from = owner.Position - center;
        float turn = WrapAngle(MathF.Atan2(offset.Z, offset.X) - MathF.Atan2(from.Z, from.X));
        StartDash(owner, (turn, GameMath.Flat(offset).Length()), GroundHeight + LandDrop, perch ? DragonFlightArrival.Perch : DragonFlightArrival.Center);

    }
    /// <summary>
    /// 許容角を超えた時だけ、角度に合う足踏みを始める。
    /// </summary>
    /// <param name="owner">向き直るボス</param>
    /// <param name="toTarget">相手への水平ベクトル</param>
    internal void FaceOnFloor(BossController owner, Vector3 toTarget) {

        if (toTarget.LengthSquared() < 1.0e-4f) {

            return;

        }

        float signed = TurnAngle(owner.Forward, toTarget);
        if (MathF.Abs(signed) > Settings.Landing.TurnTolerance) {

            Change(new DragonTurnPhase(signed));

        }

    

    }
    /// <summary>
    /// 繰り返し表示の前に、指定されたつなぎのClipを一度だけ再生する。
    /// </summary>
    /// <param name="owner">再生するボス</param>
    /// <param name="transitionClip">つなぎのClip名。空なら繰り返しを始める</param>
    internal void StartPhaseClip(BossController owner, string transitionClip) {

        if (transitionClip.Length == 0) {

            PlayPhaseClip(owner);
            return;

        }

        owner.Animator.Play(new AnimationPlayback() { Clip = transitionClip, Restart = true, Loop = false, Speed = 1.0f });
        TransitionPlaying = true;

    

    }
    /// <summary>
    /// 現在の段階が選ぶClipを繰り返し再生する。
    /// </summary>
    /// <param name="owner">再生するボス</param>
    /// <param name="crossfade">今回だけの補間秒数。nullなら通常の設定を使う</param>
    internal void PlayPhaseClip(BossController owner, float? crossfade = null) {

        TransitionPlaying = false;
        owner.Animator.Play(new AnimationPlayback() { Clip = Phase.LoopClip(this), Restart = crossfade is not null, Loop = true, Speed = 1.0f, Crossfade = crossfade });

    }
    /// <summary>
    /// 接地を受けて攻撃回数と待機時間を決め、地上の段階へ移る。
    /// </summary>
    /// <param name="owner">接地したボス</param>
    private void OnSettled(BossController owner) {

        Started = true;
        DragonLandingSettings landing = Settings.Landing;
        GroundAttacksLeft = Footing.Perched ? Random.Next(Settings.Perch.MinimumAttacks, Settings.Perch.MaximumAttacks + 1)
            : Random.Next(landing.MinimumAttacks, landing.MaximumAttacks + 1);
        GroundIdle = 0.0f;
        HoversSinceGround = 0;
        ReturnToFloor(0.0f);

    }
    /// <summary>
    /// 足場を離れる時に表示補正を解き、現在地でのホバーを始める。
    /// </summary>
    /// <param name="owner">足場を離れるボス</param>
    private void OnLeaving(BossController owner) {

        Phase.StopFacing(this);
        TransitionPlaying = false;
        Change(new DragonHoverPhase());

    }

}
