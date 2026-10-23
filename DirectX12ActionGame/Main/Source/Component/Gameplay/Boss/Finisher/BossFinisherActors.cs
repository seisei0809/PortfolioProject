using System.Numerics;
using Seisei3DActionGame.Data;
using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 演出が所有する操作・位置・重力・無敵だけを取得し、終了時に返す。
/// </summary>
internal sealed class BossFinisherActors : IDisposable {

    /// <summary>
    /// 開始前のPlayerの操作停止を保持する。
    /// </summary>
    private readonly bool _locked;
    /// <summary>
    /// 開始前のPlayerの無敵を保持する。
    /// </summary>
    private readonly bool _playerInvulnerable;
    /// <summary>
    /// 開始前のボスの無敵を保持する。
    /// </summary>
    private readonly bool _bossInvulnerable;
    /// <summary>
    /// 開始前のPlayerの重力停止を保持する。
    /// </summary>
    private readonly bool _playerGravity;
    /// <summary>
    /// 開始前のボスの重力停止を保持する。
    /// </summary>
    private readonly bool _bossGravity;
    /// <summary>
    /// 開始前のボスの判定開始の抑止を保持する。
    /// </summary>
    private readonly bool _strikesSuppressed;
    /// <summary>
    /// 二重解放を防ぐ状態を保持する。
    /// </summary>
    private bool _disposed;
    /// <summary>
    /// 壁の内側で成立する配置と地上経路の問い合わせを保持する。
    /// </summary>
    private BossFinisherPlacement _placement;

    /// <summary>
    /// 演出のボスを取得する。
    /// </summary>
    internal BossController Boss { get; }
    /// <summary>
    /// 演出のPlayerを取得する。
    /// </summary>
    internal PlayerController Player => Boss.Player;
    /// <summary>
    /// 検証済み設定を取得する。
    /// </summary>
    internal BossAerialFinishSettings Settings => Boss.Profile.Finish.Aerial;
    /// <summary>
    /// 選んだ離陸位置からボスへ向く構図の水平軸を取得する。
    /// </summary>
    internal Vector3 Axis => _placement.Axis;
    /// <summary>
    /// 通常の後方回避に使う開始時のボスからPlayerへの軸を取得する。
    /// </summary>
    internal Vector3 ApproachAxis { get; private set; }
    /// <summary>
    /// 水平軸に直交する方向を取得する。
    /// </summary>
    internal Vector3 Side => GameMath.RightOf(Axis);
    /// <summary>
    /// 開始時のPlayerの足元を取得する。
    /// </summary>
    internal Vector3 Start { get; private set; }
    /// <summary>
    /// 通常と同じ後方回避のClip・尺・移動窓を取得する。
    /// </summary>
    internal ActionTimeline DodgeTimeline { get; }
    /// <summary>
    /// 後方回避を終えて高速移動を始める足元を取得する。
    /// </summary>
    internal Vector3 Retreat => DodgePosition(DodgeTimeline.Duration);
    /// <summary>
    /// ボス背後の離陸位置を取得する。
    /// </summary>
    internal Vector3 Takeoff => _placement.Takeoff;
    /// <summary>
    /// 背後上空の構えの足元を取得する。
    /// </summary>
    internal Vector3 Airborne => Takeoff + Vector3.UnitY * Settings.Motion.JumpHeight;
    /// <summary>
    /// 倒れ込む体の横へ離した着地点を取得する。
    /// </summary>
    internal Vector3 Landing => _placement.Landing;
    /// <summary>
    /// ボスの時間倍率と独立したアニメーション倍率を取得または設定する。
    /// </summary>
    internal float BossAnimationScale { get; set; } = 1;
    /// <summary>
    /// Playerを壁の内側の瞬間移動先へ移し終えたかを取得する。
    /// </summary>
    internal bool PlayerPlaced { get; private set; }
    /// <summary>
    /// 放出後の飛ぶ斬撃の表示を取得する。
    /// </summary>
    internal FlyingSlashWave Slash { get; }
    /// <summary>
    /// 溜めの飛ぶ斬撃の設定を取得する。
    /// </summary>
    internal BossFlyingSlashSettings SlashSettings { get; }
    /// <summary>
    /// 溜めと発射を含む斬撃のTimelineを取得する。
    /// </summary>
    internal ActionTimeline SlashCast { get; }
    /// <summary>
    /// 発射時刻を持つwaveイベントを取得する。
    /// </summary>
    internal StrikeTimelineEvent SlashWave { get; }
    /// <summary>
    /// 最終せめぎあいの終了後に必要な制御だけを取得する。
    /// </summary>
    /// <param name="boss">所有するボス</param>
    internal BossFinisherActors(BossController boss) {

        Boss = boss;
        DodgeTimeline = ActionTimeline.Load(boss.AssetManager, Player.JustDodgeTimelinePath);
        _locked = Player.ControlLocked;
        _playerInvulnerable = Player.ExternallyInvulnerable;
        _bossInvulnerable = boss.ScriptedInvulnerable;
        _playerGravity = Player.Motor.SuspendGravity;
        _bossGravity = boss.SuspendGravity;
        _separation = (Player.BodySeparationEnabled, boss.BodySeparationEnabled);
        _strikesSuppressed = boss.Strikes.Suppressed;
        Start = Player.Position;
        ApproachAxis = GameMath.FlatDirection(Start - boss.Position, float.Epsilon, boss.Forward);
        _placement = new BossFinisherPlacement(boss, boss.Position, ApproachAxis);
        BossAttackSettings slashAttack = boss.Profile.GetAttack(boss.Profile.Finish.Aerial.Opening.SlashAttack);
        SlashSettings = DataValidation.Required(slashAttack.FlyingSlash, "Finisher opening requires flyingSlash settings.");
        SlashCast = ActionTimeline.Load(boss.AssetManager, slashAttack.Timeline);
        SlashWave = FlyingSlashWave.FindWave(SlashCast);
        Slash = new FlyingSlashWave(boss, SlashSettings, SlashWave);
        // ボスを別の場所へ移さず、外周では演出側の配置だけを内側へ選び直す。
        Player.SetControlLocked(true);
        Player.SetCinematicPose(true);
        Player.ExternallyInvulnerable = true;
        boss.ScriptedInvulnerable = true;
        Player.Motor.SuspendGravity = true;
        boss.SuspendGravity = true;
        Player.BodySeparationEnabled = false;
        boss.BodySeparationEnabled = false;
        boss.Strikes.Clear();
        boss.Strikes.Suppressed = true;
        boss.Timeline.Stop();
        boss.Motor.FaceImmediately(ApproachAxis);

    }

    /// <summary>
    /// 終了・中断・再戦で、自分が変更した制御を一度だけ返す。
    /// </summary>
    public void Dispose() {

        if (_disposed) {

            return;

        }

        _disposed = true;
        Slash.Stop();
        Player.ShowCinematicDodge(null);
        Player.SetExpressionOverride(null);
        Player.SetCinematicPose(false);
        Player.SetControlLocked(_locked);
        Player.ExternallyInvulnerable = _playerInvulnerable;
        Boss.ScriptedInvulnerable = _bossInvulnerable;
        Boss.Strikes.Suppressed = _strikesSuppressed;
        Player.Motor.SuspendGravity = _playerGravity;
        Boss.SuspendGravity = _bossGravity;
        Player.BodySeparationEnabled = _separation.Player;
        Boss.BodySeparationEnabled = _separation.Boss;
        Boss.Animator.SetPaused(false);
        BossAnimationScale = 1;

    }

    /// <summary>
    /// 足元の連続軌跡をMotor中心へ変換して反映する。
    /// </summary>
    /// <param name="feet">足元のWorld位置</param>
    internal void MovePlayer(Vector3 feet) => Player.Motor.Teleport(_placement.Constrain(Player.Position, feet) + Vector3.UnitY * Player.FootOffset);
    /// <summary>
    /// 中央へ跳んだ後の配置を、新しい基準の足元・軸・Playerの瞬間移動先で組み直す。
    /// </summary>
    /// <param name="bossFoot">基準となる足元（闘技場の中央）</param>
    /// <param name="axis">基準の足元からPlayerへ向かう水平方向</param>
    /// <param name="playerStart">Playerを瞬間移動させる足元</param>
    internal void Restage(Vector3 bossFoot, Vector3 axis, Vector3 playerStart) {

        _placement = new BossFinisherPlacement(Boss, bossFoot, axis);
        ApproachAxis = axis;
        Start = playerStart;

    }
    /// <summary>
    /// 壁の内側で成立する移動先の足元を求める。
    /// </summary>
    /// <param name="from">移動元の足元</param>
    /// <param name="target">求める足元と高度</param>
    /// <returns>壁の内側の足元</returns>
    internal Vector3 ConstrainFoot(Vector3 from, Vector3 target) => _placement.Constrain(from, target);
    /// <summary>
    /// Playerを壁の内側の瞬間移動先へ一度だけ直接移し、ボスの方向の反対を向かせる。
    /// </summary>
    internal void PlacePlayerAtStart() {

        if (PlayerPlaced) {

            return;

        }

        PlayerPlaced = true;

        // 瞬間移動は経路の当たり判定を通さない。ボスの体が間に挟まっても止まらないよう、移動先へ直接置く（移動先は中央から壁の内側へ収め済み）。
        Player.Motor.Teleport(Start + Vector3.UnitY * Player.FootOffset);
        Player.Motor.FaceImmediately(-ApproachAxis);

    }
    /// <summary>
    /// ボス側から壁判定を通し、演出の視点を外周の内側へ収める。
    /// </summary>
    /// <param name="position">求める視点のWorld位置</param>
    /// <returns>壁の内側の視点</returns>
    internal Vector3 ConstrainCamera(Vector3 position) => _placement.Constrain(Boss.Position, position);
    /// <summary>
    /// 通常の移動窓に従い、ボスを向いたまま直線で後退する足元を求める。
    /// </summary>
    /// <param name="elapsed">回避開始からの実秒数</param>
    /// <returns>ボスと反対側へ下がった足元</returns>
    internal Vector3 DodgePosition(float elapsed) {

        float distance = 0;
        foreach (TimelineWindow window in DodgeTimeline.Windows) {

            if (window.Type == TimelineWindowType.Move) {

                distance += window.Distance * Math.Clamp((elapsed - window.Start) / (window.End - window.Start), 0, 1);

            }

        }
        return _placement.Constrain(Start, Start + ApproachAxis * distance);

    }
    /// <summary>
    /// 後退した位置からボスの横を抜ける高速移動の足元を求める。
    /// </summary>
    /// <param name="t">0から1の進行度</param>
    /// <returns>開始位置から背後へ続くWorld位置</returns>
    internal Vector3 Bypass(float t) {

        Vector3 control = _placement.Control;
        return Retreat * ((1 - t) * (1 - t)) + control * (2 * (1 - t) * t) + Takeoff * (t * t);

    }
    /// <summary>
    /// 成功前に使う構えを再生する。
    /// </summary>
    /// <param name="clip">再生するClip</param>
    /// <param name="loop">終了後も繰り返すか</param>
    /// <param name="speed">再生速度の倍率（1で通常速度）</param>
    internal void PlayerPose(string clip, bool loop = false, float speed = 1.0f) => Player.PlayPose(clip, loop, speed);
    /// <summary>
    /// 通常の攻撃Timelineを発火させず、既存のボスClipだけを再生する。
    /// </summary>
    /// <param name="clip">再生するClip</param>
    /// <param name="loop">終了後も繰り返すか</param>
    internal void BossPose(string clip, bool loop = false) => Boss.Animator.Play(new AnimationPlayback { Clip = clip, Loop = loop, Restart = true });
    /// <summary>
    /// 放出後の飛ぶ斬撃の表示を、回避の減速と同じボスの時計で進める。
    /// </summary>
    /// <param name="deltaSeconds">このFrameの実秒数</param>
    internal void TickSlash(float deltaSeconds) => Slash.Advance(deltaSeconds * BossAnimationScale);
    /// <summary>
    /// ボスの倒れ込みを現在の時間倍率で進め、Deathが終わったかを返す。
    /// </summary>
    /// <param name="deltaSeconds">このFrameの実秒数</param>
    /// <returns>倒れ込みの時間が終わったか</returns>
    internal bool TickBossFall(float deltaSeconds) => Boss.Timeline.Tick(deltaSeconds * BossAnimationScale);
    /// <summary>
    /// 実際に描かれた右手の骨に掌の発光中心を合わせる。
    /// </summary>
    /// <returns>掌の直前のWorld位置</returns>
    internal Vector3 Palm() {

        if (!EffekseerSpawner.TryGetBoneWorldPosition(Player, Settings.RightHandBone, out Vector3 point)) {

            throw new InvalidOperationException("Finisher requires the configured right-hand bone.");

        }

        return point + Player.Forward * Settings.PalmOffset;

    }

    /// <summary>
    /// 開始前の両者の押し出し参加を保持する。
    /// </summary>
    private readonly (bool Player, bool Boss) _separation;

}
