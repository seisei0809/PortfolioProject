using System.Numerics;
using Seisei3DActionGame.Framework;
using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 移動練習の目的地の地面を照らし、目的地がなくなったら光を消す。
/// </summary>
[SceneComponent("TutorialDestinationLight")]
public sealed class TutorialDestinationLight : Component {

    /// <summary>
    /// 移動先を持つ進行ComponentのGameObjectを保持する。
    /// </summary>
    [SerializeField]
    private GameObject? session = null;
    /// <summary>
    /// 目的地の地面から照明までの高さを保持する。
    /// </summary>
    [SerializeField]
    private float height = 0.5f;

    /// <summary>
    /// 実際の移動先を読む進行Componentを保持する。
    /// </summary>
    private TutorialSession? progress;
    /// <summary>
    /// 地面へ目的地の色を当てる照明を保持する。
    /// </summary>
    private PointLight? light;

    /// <summary>
    /// 進行と照明を解決し、最初の目的地が確定するまで消灯する。
    /// </summary>
    public override void Start() {

        progress = session.RequireComponent<TutorialSession>("TutorialDestinationLight.sessionにはTutorialSessionが必要です。");
        light = GameObject.RequireComponent<PointLight>("TutorialDestinationLightにはPointLightが必要です。");
        SettingsValidation.Number(height, "TutorialDestinationLight.height", 0, inclusiveMinimum: false);
        light.Enabled = false;

    }
    /// <summary>
    /// 往路と復路の移動先へ光を合わせ、移動練習の終了時に消灯する。
    /// </summary>
    /// <param name="deltaSeconds">このFrameの秒数</param>
    public override void LateUpdate(float deltaSeconds) {

        if (light is null) {

            return;

        }
        light.Enabled = progress?.Destination is not null;
        if (progress?.Destination is Vector3 target) {

            Vector3 position = target + Vector3.UnitY * height;
            GameObject.Transform.Position = [position.X, position.Y, position.Z];

        }

    }
    /// <summary>
    /// 追従を無効にした時に照明だけが残ることを防ぐ。
    /// </summary>
    /// <param name="active">追従Componentが有効か</param>
    protected override void OnActiveStateChanged(bool active) {

        if (!active && light is not null) {

            light.Enabled = false;

        }

    }

}
