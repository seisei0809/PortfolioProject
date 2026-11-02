using System.Numerics;
using Seisei3DActionGame.Framework;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 移動練習の目的地をCameraへ渡し、練習終了時に自分の注視だけを解除する。
/// </summary>
[SceneComponent("TutorialDestinationFocus")]
public sealed class TutorialDestinationFocus : Component {

    /// <summary>
    /// 目的地を持つ進行ComponentのGameObjectを保持する。
    /// </summary>
    [SerializeField]
    private GameObject? session = null;
    /// <summary>
    /// 注視を切り替えるCameraのGameObjectを保持する。
    /// </summary>
    [SerializeField]
    private GameObject? camera = null;
    /// <summary>
    /// 地面から注視位置までの高さを保持する。
    /// </summary>
    [SerializeField]
    private float focusHeight = 1.0f;

    /// <summary>
    /// 目的地の取得元を保持する。
    /// </summary>
    private TutorialSession? progress;
    /// <summary>
    /// 注視の送り先を保持する。
    /// </summary>
    private PlayerCameraRig? rig;

    /// <summary>
    /// 目的地とCameraの参照を解決する。
    /// </summary>
    public override void Start() {

        progress = session.RequireComponent<TutorialSession>("TutorialDestinationFocus.sessionにはTutorialSessionが必要です。");
        rig = camera.RequireComponent<PlayerCameraRig>("TutorialDestinationFocus.cameraにはPlayerCameraRigが必要です。");
        SettingsValidation.Number(focusHeight, "TutorialDestinationFocus.focusHeight", 0);

    }
    /// <summary>
    /// 往路・復路の目的地を注視し、次の練習へ移ったら解除する。
    /// </summary>
    /// <param name="deltaSeconds">このFrameの秒数</param>
    public override void Update(float deltaSeconds) {

        if (progress?.Destination is Vector3 point) {

            rig?.SetPointFocus(this, point + Vector3.UnitY * focusHeight);

        }
        else {

            rig?.ReleasePointFocus(this);

        }

    }
    /// <summary>
    /// 無効化で注視を残さない。
    /// </summary>
    /// <param name="active">実効Active状態</param>
    protected override void OnActiveStateChanged(bool active) {

        if (!active) {

            rig?.ReleasePointFocus(this);

        }

    }
    /// <summary>
    /// Scene終了時に自分の注視要求を解放する。
    /// </summary>
    public override void OnDestroy() => rig?.ReleasePointFocus(this);

}
