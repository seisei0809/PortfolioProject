using System.Numerics;
using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 移動の一段階。段階固有の経過時間と動作を持ち、状態機械の通知を受け取る。
/// </summary>
internal abstract class DragonFlightPhase : IState<DragonFlightContext> {

    /// <summary>
    /// この段階の経過秒数。別の段階のタイマーとは共有しない。
    /// </summary>
    protected float Elapsed;

    /// <summary>
    /// HUDと待機処理へ渡す段階名を取得する。
    /// </summary>
    public abstract string DisplayName { get; }
    /// <summary>
    /// 同じ床の範囲に移動を制限する段階かを取得する。
    /// </summary>
    internal virtual bool OnFloor => false;
    /// <summary>
    /// 相手が別の床へ移った時に離陸を優先するかを取得する。
    /// </summary>
    internal virtual bool FollowsTargetFloor => false;
    /// <summary>
    /// 拘束で床を失った場合に、その場のホバーへ戻すかを取得する。
    /// </summary>
    internal virtual bool RestartsWhenUnsupported => true;

    /// <summary>
    /// この段階の経過時間を初期化する。床へ戻る時は直前の動作時間を引き渡す。
    /// </summary>
    /// <param name="elapsed">引き渡す経過秒数</param>
    protected DragonFlightPhase(float elapsed = 0.0f) => Elapsed = elapsed;
    /// <summary>
    /// 開始時に必要な表示と移動を用意する。
    /// </summary>
    /// <param name="context">移動の所有者と共有データ</param>
    public virtual void Enter(DragonFlightContext context) {

    }
    /// <summary>
    /// この段階の動作を進める。
    /// </summary>
    /// <param name="context">移動の所有者と共有データ</param>
    /// <param name="deltaSeconds">このFrameの行動秒数</param>
    public abstract void Tick(DragonFlightContext context, float deltaSeconds);
    /// <summary>
    /// 段階を終了する。表示の引き渡しは各遷移の開始処理で行う。
    /// </summary>
    /// <param name="context">移動の所有者と共有データ</param>
    public virtual void Exit(DragonFlightContext context) {

    }
    /// <summary>
    /// 攻撃を選ぶ際の姿勢名を返す。
    /// </summary>
    /// <param name="context">移動の所有者と共有データ</param>
    /// <returns>攻撃のstanceと照合する姿勢</returns>
    internal virtual string Stance(DragonFlightContext context) => DragonFlightLocomotion.AirStance;
    /// <summary>
    /// 移動が攻撃を始められる位置・段階にあるかを返す。
    /// </summary>
    /// <param name="context">移動の所有者と共有データ</param>
    /// <returns>今すぐ攻撃を開始できるか</returns>
    internal virtual bool ReadyToAttack(DragonFlightContext context) => false;
    /// <summary>
    /// 待機へ戻った時に、現在の段階の繰り返し表示を再開する。
    /// </summary>
    /// <param name="context">移動の所有者と共有データ</param>
    internal virtual void Resume(DragonFlightContext context) => context.PlayPhaseClip(context.Owner);
    /// <summary>
    /// 攻撃や被弾へ割り込まれる時の引き渡しを行う。
    /// </summary>
    /// <param name="context">移動の所有者と共有データ</param>
    internal virtual void Pause(DragonFlightContext context) {

    }
    /// <summary>
    /// 位置拘束が解けた最初のFrameに呼ばれる。拘束の間に動かされた今の位置から、移動を続けられるようにする。
    /// </summary>
    /// <param name="context">移動の所有者と共有データ</param>
    internal virtual void ResumeAfterHold(DragonFlightContext context) {

    }
    /// <summary>
    /// 足踏みの表示補正を終了する。補正を持たない段階では何もしない。
    /// </summary>
    /// <param name="context">移動の所有者と共有データ</param>
    internal virtual void StopFacing(DragonFlightContext context) {

    }
    /// <summary>
    /// 次に攻撃を開始したことを、この段階の回数へ反映する。
    /// </summary>
    /// <param name="context">移動の所有者と共有データ</param>
    internal virtual void OnAttackStarted(DragonFlightContext context) {

    }
    /// <summary>
    /// この段階で繰り返し再生するClipを返す。
    /// </summary>
    /// <param name="context">移動の所有者と共有データ</param>
    /// <returns>繰り返すClip名</returns>
    internal virtual string LoopClip(DragonFlightContext context) => context.Settings.HoverClip;
    /// <summary>
    /// 回る床に運ばれた正面を適用する。経路を持つ段階は経路も一緒に回す。
    /// </summary>
    /// <param name="context">移動の所有者と共有データ</param>
    /// <param name="pivot">足場の回転中心</param>
    /// <param name="radians">足場が回った角度（ラジアン）</param>
    /// <param name="facing">足場が運んだ後の正面</param>
    internal virtual void Carry(DragonFlightContext context, Vector3 pivot, float radians, Vector3 facing) => context.Owner.Motor.FaceImmediately(facing);

}
