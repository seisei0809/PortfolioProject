using System.Numerics;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 共通のボス移動の入口を、ドラゴンの状態機械と足場へ接続する。
/// </summary>
internal sealed class DragonFlightLocomotion : BossLocomotion {

    /// <summary>
    /// 地上攻撃と照合する姿勢名。
    /// </summary>
    internal const string GroundStance = "ground";
    /// <summary>
    /// 空中攻撃と照合する姿勢名。
    /// </summary>
    internal const string AirStance = "air";
    /// <summary>
    /// 回廊専用の攻撃と照合する姿勢名。
    /// </summary>
    internal const string PerchStance = "perch";
    /// <summary>
    /// 移動の状態機械と共有データ。Locomotionと同じ寿命で所有する。
    /// </summary>
    private readonly DragonFlightContext _context;

    /// <summary>
    /// 現在の移動段階の名前を取得する。
    /// </summary>
    internal override string DisplayName => _context.Phase.DisplayName;
    /// <summary>
    /// 攻撃候補と照合する現在の姿勢を取得する。
    /// </summary>
    internal override string Stance => _context.Stance;
    /// <summary>
    /// 攻撃と共有する床の窓口を取得する。
    /// </summary>
    internal DragonFooting Footing => _context.Footing;

    /// <summary>
    /// ドラゴンの移動段階と足場を組み立てる。
    /// </summary>
    /// <param name="owner">移動するドラゴン</param>
    /// <param name="settings">周回と離着陸の設定</param>
    /// <param name="random">行き先と攻撃回数を選ぶ乱数</param>
    internal DragonFlightLocomotion(DragonBossController owner, DragonFlightSettings settings, Random random) => _context = new DragonFlightContext(owner, settings, random);
    /// <summary>
    /// 接地を確かめ、現在の段階に合う表示で待機を再開する。
    /// </summary>
    /// <param name="owner">待機を始めるボス</param>
    internal override void Begin(BossController owner) {

        Footing.UpdateScale(owner);
        bool lifted = Footing.OnFloor && !Footing.HasGroundSupport(owner, Footing.Floor);
        if (!_context.Started || lifted) {

            _context.Started = true;
            Footing.SetLandingHeight(_context.Settings.Landing.FloorHeight);
            Footing.LeaveFloor(owner);

        }
        _context.Phase.Resume(_context);

    }
    /// <summary>
    /// 待機へ割り込まれた時の表示の引き渡しを、現在の段階へ任せる。
    /// </summary>
    /// <param name="owner">待機を終えるボス</param>
    internal override void End(BossController owner) => _context.Phase.Pause(_context);
    /// <summary>
    /// 間合いを詰める動きを始めず、現在の移動だけを続ける。
    /// </summary>
    /// <param name="owner">移動するボス</param>
    /// <param name="deltaSeconds">このFrameの行動秒数</param>
    internal override void Hold(BossController owner, float deltaSeconds) => _context.Tick(deltaSeconds, reposition: false);
    /// <summary>
    /// 正面は各移動段階で更新するため、共通の向き直りを重ねない。
    /// </summary>
    /// <param name="owner">移動するボス</param>
    /// <param name="deltaSeconds">このFrameの行動秒数</param>
    internal override void Face(BossController owner, float deltaSeconds) {

    }
    /// <summary>
    /// 現在の段階が攻撃の開始条件を満たすかを返す。位置を拘束されている間は段階を進められないため、
    /// その場で出せる攻撃をいつでも始められるようにする（選ぶ攻撃は抽選側でその場の物に絞る）。
    /// </summary>
    /// <param name="owner">攻撃するボス</param>
    /// <returns>今すぐ攻撃を開始できるか</returns>
    internal override bool ReadyToAttack(BossController owner) => owner.Motor.IsMovementRestricted || _context.Phase.ReadyToAttack(_context);
    /// <summary>
    /// 回廊の相手や回廊上の地上戦では、その場所で禁止された攻撃を候補から外す。
    /// 足踏みの直後に逆向きへ一回転する攻撃も外す（足踏みの前の向きへ戻って見えるため）。
    /// </summary>
    /// <param name="owner">自分と相手の位置を読むボス</param>
    /// <param name="attack">候補の攻撃</param>
    /// <returns>候補に残す場合はtrue</returns>
    internal override bool AllowsAttack(BossController owner, BossAttackSettings attack) => !_context.SpinsAgainstTurn(attack)
        && (!_context.Settings.RingExcludedAttacks.Contains(attack.Id)
        || !(_context.Settings.Lanes.LaneAt(_context.Radius(owner.Target.Position)) >= 0 || Footing.OnFloor && Footing.Lane >= 0));
    /// <summary>
    /// 現在の段階を進め、地上では相手との向きと間合いを整える。
    /// </summary>
    /// <param name="owner">移動するボス</param>
    /// <param name="deltaSeconds">このFrameの行動秒数</param>
    /// <param name="distance">相手との水平距離</param>
    /// <param name="angle">相手までの角度差（度）</param>
    internal override void Approach(BossController owner, float deltaSeconds, float distance, float angle) => _context.Tick(deltaSeconds, reposition: true);
    /// <summary>
    /// 攻撃を開始した回数を、現在の移動段階へ通知する。
    /// </summary>
    /// <param name="owner">攻撃するボス</param>
    internal override void OnAttackStarted(BossController owner) => _context.Phase.OnAttackStarted(_context);
    /// <summary>
    /// 床の回転を、現在の位置・正面・経路へ反映する。
    /// </summary>
    /// <param name="owner">運ぶボス</param>
    /// <param name="deltaSeconds">このFrameの行動秒数</param>
    internal override void Carry(BossController owner, float deltaSeconds) => _context.Carry(owner, deltaSeconds);
    /// <summary>
    /// 攻撃Timelineによる移動を、今いる床の範囲に収める。空中では制限しない。
    /// </summary>
    /// <param name="owner">移動するボス</param>
    /// <param name="displacement">このFrameの移動量</param>
    /// <returns>床の縁を越えない移動量</returns>
    internal override Vector3 ConstrainMotion(BossController owner, Vector3 displacement) => Footing.OnFloor
        ? Footing.LimitFloorMotion(owner, owner.Position, owner.Position + displacement) - owner.Position : displacement;
    /// <summary>
    /// 攻撃を伴わずに着地点へ飛び移り、通常の着地へつなぐ。
    /// </summary>
    /// <param name="owner">着地するボス</param>
    /// <param name="point">回転する床に結び付いた点</param>
    /// <param name="perch">回廊専用の姿勢を使うか</param>
    internal void BeginLanding(BossController owner, DragonFloorPoint point, bool perch = false) => _context.BeginLanding(owner, point, perch);
    /// <summary>
    /// 再戦のために移動段階と床の接続を初期状態へ戻す。
    /// </summary>
    internal override void Reset() => _context.Reset();

}
