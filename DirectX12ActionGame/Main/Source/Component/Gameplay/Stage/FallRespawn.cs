using System.Numerics;
using Seisei3DActionGame.Framework;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 落下したプレイヤーの操作を止め、減ったHPが残っていれば開始位置へ呼び直す。死亡時は通常の死亡処理へ渡す。
/// </summary>
[SceneComponent("FallRespawn")]
public sealed class FallRespawn : Component {

    /// <summary>
    /// 落下を見張るプレイヤーのGameObjectを保持する。
    /// </summary>
    [SerializeField]
    private GameObject? target = null;
    /// <summary>
    /// 落ちる間に位置を止めるPlayerCameraRigのGameObjectを保持する。
    /// </summary>
    [SerializeField]
    private GameObject? camera = null;
    /// <summary>
    /// 呼び直しに使う登場演出のGameObjectを保持する。
    /// </summary>
    [SerializeField]
    private GameObject? intro = null;
    /// <summary>
    /// これより下へ落ちたら呼び直す足元の高さ（m）を保持する。
    /// </summary>
    [SerializeField]
    private float minimumHeight = -10.0f;
    /// <summary>
    /// 落ちたと判定してから呼び直すまでの秒数を保持する。
    /// </summary>
    [SerializeField]
    private float respawnDelay = 1.2f;
    /// <summary>
    /// 落ちた時に減らすHPを保持する。
    /// </summary>
    [SerializeField]
    private float fallDamage = 10.0f;

    /// <summary>
    /// 見張るプレイヤーを保持する。
    /// </summary>
    private PlayerController? player;
    /// <summary>
    /// 落ちる間に位置を止めるCameraの追従部品を保持する。
    /// </summary>
    private PlayerCameraRig? rig;
    /// <summary>
    /// 呼び直しに使う登場演出を保持する。
    /// </summary>
    private PlayerWarpIntro? warp;
    /// <summary>
    /// 呼び直す位置（開始時の論理位置）を保持する。
    /// </summary>
    private Vector3 spawn;
    /// <summary>
    /// 落ちる間のカメラを保持する。落ちていない時はnull。
    /// </summary>
    private FallDeathCamera? falling;
    /// <summary>
    /// 落ちたと判定してからの経過秒を保持する。
    /// </summary>
    private float waited;
    /// <summary>
    /// 落ちる前にロックオンしていた相手を保持する。呼び直しが終わった時に戻す。
    /// </summary>
    private LockOnTarget? relock;
    /// <summary>
    /// 呼び直しの描き出しが終わるのを待っているかを保持する。
    /// </summary>
    private bool replaying;

    /// <summary>
    /// 落下を見張っているかを取得する。落ちてから呼び直すまでの間はtrue。
    /// </summary>
    public bool Respawning => falling is not null;

    /// <summary>
    /// 設定を検証し、プレイヤー・カメラ・登場演出を取得する。
    /// </summary>
    public override void Start() {

        SettingsValidation.Finite(minimumHeight, "FallRespawn.minimumHeight");
        SettingsValidation.Number(respawnDelay, "FallRespawn.respawnDelay");
        SettingsValidation.Require(float.IsFinite(fallDamage) && fallDamage > 0.0f, "FallRespawn.fallDamage", "0より大きい有限値を指定してください。");
        player = target.RequireComponent<PlayerController>("FallRespawn.targetにはPlayerControllerが必要です。");
        rig = camera.RequireComponent<PlayerCameraRig>("FallRespawn.cameraにはPlayerCameraRigが必要です。");
        warp = intro.RequireComponent<PlayerWarpIntro>("FallRespawn.introにはPlayerWarpIntroが必要です。");
        spawn = player.GameObject.Transform.GetPosition();

    }
    /// <summary>
    /// 落ちたらカメラを止めて待ち、時間が来たら開始位置へ戻して登場演出から始め直す。
    /// </summary>
    /// <param name="deltaSeconds">前Frameからの経過秒数</param>
    public override void Update(float deltaSeconds) {

        if (player is null || rig is null || warp is null || !player.IsRuntimeReady || !player.IsAlive) {

            return;

        }
        if (replaying) {

            if (!warp.Finished) {

                return;

            }

            // 呼び直しが終わったら戦闘へ戻し、落ちる前のロックオンへ戻す。
            replaying = false;
            player.PhasedOut = false;
            if (relock is { IsTargetable: true } && player.LockOnTarget is null) {

                player.SetLockOnTarget(relock);

            }

            relock = null;
            return;

        }
        if (falling is null) {

            if (player.Position.Y >= minimumHeight || warp.PlayingCinematic) {

                return;

            }

            // 落ちた後にスキルで浮いて戻れないよう、操作と実行中の行動をここで止める。解除は呼び直しの描き出しの終わりに行う。
            // 演出扱いにはしないので、黒帯は出さずボスも動き続ける。カメラはその場に止めて落ちていく姿を見下ろす。
            player.SetInputSuspended(true);
            player.ExternallyInvulnerable = true;
            // 落ちてから呼び直しが終わるまでは戦闘から外す。攻撃は素通りし（回避扱いにもならない）、ボスとぶつかっても押されない。
            player.PhasedOut = true;
            relock = player.LockOnTarget;
            // 落ちた瞬間の位置と画角のまま、落ちていくプレイヤーを追って見る。
            falling = new FallDeathCamera(rig.CurrentView, player);
            rig.SetDirector(falling);
            // 落下のダメージで倒れた場合は、カメラを止めたまま通常の死亡の流れへ任せ、呼び直さない。
            if (player.TakeUnattributedDamage(fallDamage)) {

                return;

            }
            waited = 0.0f;
            return;

        }
        waited += deltaSeconds;
        if (waited < respawnDelay) {

            return;

        }

        // 開始位置へ戻し、登場演出がカメラを引き継いでから落下のカメラを手放す。
        player.Motor.Teleport(spawn);
        warp.Replay();
        rig.ReleaseDirector(falling);
        // 落下中に見下ろした角度のまま戻さず、呼び直した位置の背後からの通常の角度へ向け直す。
        rig.AlignBehindPlayerTowards(player.Position + player.Forward * 10.0f);
        falling = null;
        replaying = true;

    }

}
