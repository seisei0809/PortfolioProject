using System.Numerics;
using Seisei3DActionGame.Framework;
using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 戦闘とは独立して一つの台本を再生し、同じ開始配置から任意の時刻を撮る。
/// </summary>
internal sealed class EditorCinematicPreview : IDisposable {

    /// <summary>
    /// プレビューで使用する共有の実行環境を保持する。
    /// </summary>
    private readonly GameContext context;
    /// <summary>
    /// プレイヤーとカメラの準備が完了したステージを保持する。
    /// </summary>
    private readonly BossController boss;
    /// <summary>
    /// 台本の座標系の原点を保持する。
    /// </summary>
    private readonly Vector3 frameOrigin;
    /// <summary>
    /// 台本の座標系の正面を保持する。
    /// </summary>
    private readonly Vector3 frameForward;
    /// <summary>
    /// キーを評価する前のボスの足元を保持する。
    /// </summary>
    private readonly Vector3 bossStart;
    /// <summary>
    /// キーを評価する前のプレイヤーの足元を保持する。
    /// </summary>
    private readonly Vector3 playerStart;
    /// <summary>
    /// 元のSceneで指定されているボスのClipを保持する。
    /// </summary>
    private readonly string bossIdle;
    /// <summary>
    /// 元のSceneで指定されているプレイヤーのClipを保持する。
    /// </summary>
    private readonly string playerIdle;
    /// <summary>
    /// 今の編集内容を再生する台本プレイヤーを保持する。
    /// </summary>
    private BossCinematicPlayer? player;

    /// <summary>
    /// 現在表示している台本時刻を取得する。
    /// </summary>
    internal float Time => player?.Time ?? 0.0f;
    /// <summary>
    /// 現在の台本の長さを取得する。
    /// </summary>
    internal float Duration => player?.Script.Duration ?? 0.0f;
    /// <summary>
    /// 台本を通常再生中かを取得する。
    /// </summary>
    internal bool Playing { get; private set; }

    /// <summary>
    /// Scene配置を開始点として覚え、戦闘操作と重力による位置の上書きを止める。
    /// </summary>
    /// <param name="context">共有の停止と画面効果</param>
    /// <param name="boss">今回の台本に登場するボス</param>
    /// <param name="entry">台本と開始配置の定義</param>
    internal EditorCinematicPreview(GameContext context, BossController boss, EditorCinematicDefinition entry) {

        this.context = context;
        this.boss = boss;
        (frameOrigin, frameForward) = entry.Frame(boss);
        bossStart = entry.BossStart is { } bossFeet ? InFrame(bossFeet) : boss.Position;
        playerStart = entry.PlayerStart is { } playerFeet ? InFrame(playerFeet) : boss.Player.Position;
        bossIdle = entry.BossStartClip ?? boss.GameObject.GetComponent<RiggedModelRenderer>()!.CurrentAnimation;
        playerIdle = entry.PlayerStartClip ?? boss.Player.GameObject.GetComponent<RiggedModelRenderer>()!.CurrentAnimation;
        boss.SuspendGravity = true;
        boss.Motor.SuspendWallRecovery = true;
        boss.BodySeparationEnabled = false;
        boss.Player.SetControlLocked(true);
        boss.Player.SetCinematicPose(true);
        boss.Player.Motor.SuspendGravity = true;
        boss.Player.BodySeparationEnabled = false;
        boss.Player.ExternallyInvulnerable = true;
        CinematicRequests.For(boss.Scene).Request(this);
        Pause();

    }

    /// <summary>
    /// 読み直した台本を使い、Sceneを再ロードせず指定時刻を表示する。
    /// </summary>
    /// <param name="script">現在の編集中の台本</param>
    /// <param name="time">表示する台本時刻</param>
    internal void Show(BossCinematicScript script, float time) {

        Pause();
        ReleaseTracks();
        ResetActors();
        player = new BossCinematicPlayer(boss, script);
        player.BeginAt(time, frameForward, frameOrigin);

    }
    /// <summary>
    /// 表示した時刻から通常再生を始める。
    /// </summary>
    internal void Play() {

        if (player is null) {

            return;

        }
        if (player.Finished) {

            Show(player.Script, 0.0f);

        }
        Playing = true;
        boss.Scene.TimePause.Release(this);
        context.SimulationPause.Release(this);

    }
    /// <summary>
    /// 台本・Scene・Nativeの時間を止め、今の画を保持する。
    /// </summary>
    internal void Pause() {

        Playing = false;
        boss.Scene.TimePause.Set(this, true);
        context.SimulationPause.Set(this, true);

    }
    /// <summary>
    /// ゲームと同じ経過時間・時間グループで台本を進める。
    /// </summary>
    /// <param name="deltaSeconds">このFrameの実時間</param>
    internal void Update(float deltaSeconds) {

        if (!Playing || player is null) {

            return;

        }

        player.Tick(deltaSeconds * boss.Scene.TimeScale, allowSkip: false);
        if (player.Finished) {

            Pause();

        }

    }
    /// <summary>
    /// Sceneの破棄より前に、台本に生成されたものと停止要求を解放する。
    /// </summary>
    public void Dispose() {

        ReleaseTracks();
        CinematicRequests.For(boss.Scene).Release(this);
        boss.Scene.TimePause.Release(this);
        context.SimulationPause.Release(this);

    }

    /// <summary>
    /// 台本が所有する効果・カメラ・時間の速さを片付ける。
    /// </summary>
    private void ReleaseTracks() {

        player?.Dispose();
        player = null;
        boss.Effects.StopAll();
        context.ScreenEffects?.Stop();

    }
    /// <summary>
    /// 同じ開始配置に戻し、何度も時刻を移動しても相対座標がずれないようにする。
    /// </summary>
    private void ResetActors() {

        boss.Motor.Teleport(bossStart + Vector3.UnitY * boss.FootOffset);
        boss.Motor.FaceImmediately(frameForward);
        boss.Motor.SnapFacing();
        boss.Animator.Play(new AnimationPlayback { Clip = bossIdle, Restart = true });
        boss.Player.Motor.Teleport(playerStart + Vector3.UnitY * boss.Player.FootOffset);
        boss.Player.Motor.FaceImmediately(-frameForward);
        boss.Player.Motor.SnapFacing();
        boss.Player.PlayPose(playerIdle, true, 1.0f);
        boss.Player.SetExpressionOverride(null);

    }
    /// <summary>
    /// 台本の座標系で指定した初期位置を、ステージ上の位置へ変換する。
    /// </summary>
    /// <param name="offset">原点からの右・上・正面の距離</param>
    /// <returns>ステージ上の位置</returns>
    private Vector3 InFrame(float[] offset) {

        EditorCinematicDefinition.ValidatePosition(offset);
        return BossCinematicStage.Local(frameOrigin, frameForward, offset);

    }

}
