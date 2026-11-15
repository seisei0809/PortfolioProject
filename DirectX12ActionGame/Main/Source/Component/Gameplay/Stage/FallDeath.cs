using Seisei3DActionGame.Framework;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 足場から落ちたCharacterが指定の高さより下へ行ったら、その場で通常の死亡処理へ入れる。
/// Cameraを指定した場合は、死亡の瞬間の位置でCameraを止め、落ちていく対象だけを見続けさせる。
/// </summary>
[SceneComponent("FallDeath")]
public sealed class FallDeath : Component {

    /// <summary>
    /// 落下を見張るCharacterのGameObjectを保持する。
    /// </summary>
    [SerializeField]
    private GameObject? target = null;
    /// <summary>
    /// 死亡の瞬間に位置を止めるPlayerCameraRigのGameObjectを保持する。未指定なら通常の追従のまま。
    /// </summary>
    [SerializeField]
    private GameObject? camera = null;
    /// <summary>
    /// これより下へ落ちたら死亡させる足元の高さ（m）を保持する。
    /// </summary>
    [SerializeField]
    private float minimumHeight = -10.0f;

    /// <summary>
    /// 見張るCharacterを保持する。
    /// </summary>
    private Character? actor;
    /// <summary>
    /// 死亡時に位置を止めるCameraの追従部品を保持する。
    /// </summary>
    private PlayerCameraRig? rig;

    /// <summary>
    /// 設定を検証し、見張るCharacterとCameraを取得する。
    /// </summary>
    public override void Start() {

        SettingsValidation.Finite(minimumHeight, "FallDeath.minimumHeight");
        actor = target.RequireComponent<Character>("FallDeath.targetにはCharacterが必要です。");
        rig = camera is null ? null : camera.RequireComponent<PlayerCameraRig>("FallDeath.cameraにはPlayerCameraRigが必要です。");

    }
    /// <summary>
    /// 足元の高さを確かめ、下回ったら即死させてCameraをその場に止める。死亡後は何もしない。
    /// </summary>
    /// <param name="deltaSeconds">前Frameからの経過秒数</param>
    public override void Update(float deltaSeconds) {

        if (actor is null || !actor.IsAlive || actor.Position.Y >= minimumHeight || !actor.Kill()) {

            return;

        }

        // 死亡の瞬間に表示していた位置と画角のまま、落ちていく対象を追って見る。
        rig?.SetDirector(new FallDeathCamera(rig.CurrentView, actor));

    }

}
