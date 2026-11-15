using System.Numerics;
using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 離陸の開始状態・帰還先・溜めの効果を共有し、発動をController所有の場へ引き渡す。
/// </summary>
internal sealed class DragonCalderaContext {

    /// <summary>
    /// 溜めから咆哮の発動まで共有する効果。残留する場の効果とは別に解放する。
    /// </summary>
    private Seisei3DActionGame.Assets.EffekseerInstance? _charge;

    /// <summary>
    /// 攻撃を生成したドラゴンを取得する。
    /// </summary>
    internal DragonBossController Owner { get; }
    /// <summary>
    /// 発動後も隕石とマグマを進める場を取得する。Controllerが戦闘の寿命で所有する。
    /// </summary>
    internal DragonCalderaField Field { get; }
    /// <summary>
    /// 各段階と並行して進める予兆と音のTimelineを取得する。
    /// </summary>
    internal ActionTimeline Timeline { get; }
    /// <summary>
    /// 攻撃の開始時に床に立っていたか。離陸Clipの上昇を二重に加えないために使う。
    /// </summary>
    internal bool GroundLift { get; private set; }
    /// <summary>
    /// 発動後に戻る周回の位置を取得する。
    /// </summary>
    internal Vector3 ReturnPoint { get; private set; }
    /// <summary>
    /// 場と攻撃で共有する、溜め・咆哮・移動の設定を取得する。
    /// </summary>
    internal DragonCalderaSettings Motion => Field.Settings;
    /// <summary>
    /// 周回と離着陸の設定を取得する。
    /// </summary>
    internal DragonFlightSettings Flight => Owner.Flight;

    /// <summary>
    /// 所有者の残留する場へ接続し、攻撃中のTimelineを読む。
    /// </summary>
    /// <param name="owner">攻撃するドラゴン</param>
    /// <param name="settings">Profile上の技の設定</param>
    internal DragonCalderaContext(DragonBossController owner, BossAttackSettings settings) {

        Owner = owner;
        Field = owner.Caldera;
        Timeline = ActionTimeline.Load(owner.AssetManager, settings.Timeline);

    }
    /// <summary>
    /// 開始時の足場と、遠方から戻る周回の位置を確定する。
    /// </summary>
    internal void Prepare() {

        GroundLift = Owner.Footing.OnFloor;
        Vector3 center = new(Flight.Lanes.Center[0], 0, Flight.Lanes.Center[1]);
        float[] point = Flight.Lanes.CalderaCastPosition;
        Vector3 distant = new(point[0], point[1], point[2]);
        Vector3 radial = GameMath.Flat(distant - center);
        ReturnPoint = center + Vector3.Normalize(radial) * Flight.OuterOrbitRadius + Vector3.UnitY * Flight.OrbitHeight;

    }
    /// <summary>
    /// 溜めの効果を生成し、咆哮の放出まで所有する。
    /// </summary>
    internal void BeginCharge() => _charge = Owner.Effects.Spawn(Motion.ChargeEffect, Owner.AimPoint);
    /// <summary>
    /// 溜め中の効果をActorの現在の狙い位置へ合わせる。
    /// </summary>
    internal void FollowCharge() => Owner.Effects.Move(_charge, Owner.AimPoint);
    /// <summary>
    /// 溜めの効果だけを止め、場の隕石やマグマは継続する。
    /// </summary>
    internal void StopCharge() {

        Owner.Effects.Stop(_charge);
        _charge = null;

    }
    /// <summary>
    /// 設定の補間時間で、移動や溜めのClipを最初から再生する。
    /// </summary>
    /// <param name="clip">Clip名</param>
    /// <param name="loop">繰り返すか</param>
    internal void Play(string clip, bool loop) => Play(clip, loop, Motion.ClipCrossfade);
    /// <summary>
    /// 指定した補間時間で、移動や溜めのClipを最初から再生する。
    /// </summary>
    /// <param name="clip">Clip名</param>
    /// <param name="loop">繰り返すか</param>
    /// <param name="crossfade">混ぜる秒数。0なら切り替える</param>
    internal void Play(string clip, bool loop, float crossfade) => Owner.Animator.Play(new AnimationPlayback {
        Clip = clip, Loop = loop, Restart = true, Crossfade = crossfade
    });

}
