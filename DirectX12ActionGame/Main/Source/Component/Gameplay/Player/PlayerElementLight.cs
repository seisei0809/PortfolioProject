using System.Numerics;
using Seisei3DActionGame.Framework;
using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 足元から指定した高さへポイントライトを追従させ、現在の属性色へ合わせる。
/// </summary>
[SceneComponent("PlayerElementLight")]
public sealed class PlayerElementLight : Component {

    /// <summary>
    /// 追従するプレイヤーのGameObjectを保持する。
    /// </summary>
    [SerializeField]
    private GameObject? player = null;
    /// <summary>
    /// 足元から照明までの高さを保持する。
    /// </summary>
    [SerializeField]
    private float height = 0.5f;

    /// <summary>
    /// Start時に解決したプレイヤーと照明をまとめて保持する。
    /// </summary>
    private ElementLightBound? _bound;

    /// <summary>
    /// 追従先と照明を検証し、読み込み中の照明を止める。
    /// </summary>
    public override void Start() {

        PlayerController playerController = player.RequireComponent<PlayerController>("PlayerElementLight.player requires PlayerController.");
        PointLight light = GameObject.RequireComponent<PointLight>("PlayerElementLight requires PointLight.");
        SettingsValidation.Number(height, "PlayerElementLight.height", 0.0f, inclusiveMinimum: false);

        light.Enabled = false;
        _bound = new ElementLightBound { Player = playerController, Light = light };

    }
    /// <summary>
    /// 移動と属性切替が終わった状態へ照明を合わせる。
    /// </summary>
    /// <param name="deltaSeconds">実時間</param>
    public override void LateUpdate(float deltaSeconds) {

        if (_bound is not { } bound) {

            return;

        }

        bool active = bound.Player.IsRuntimeReady && bound.Player.Enabled && bound.Player.GameObject.Active && bound.Player.IsAlive;
        bound.Light.Enabled = active;
        if (!active) {

            return;

        }

        float[] color = bound.Player.ElementLightColor;
        bound.Light.Color = new Vector3(color[0], color[1], color[2]);
        Vector3 position = bound.Player.Position + Vector3.UnitY * height;
        GameObject.Transform.Position = [position.X, position.Y, position.Z];

    }

    /// <summary>
    /// 追従部品の無効化で光だけが残らないようにする。
    /// </summary>
    /// <param name="active">追従部品が有効か</param>
    protected override void OnActiveStateChanged(bool active) {

        if (!active && _bound is { } bound) {

            bound.Light.Enabled = false;

        }

    }

    /// <summary>
    /// Start時に解決したプレイヤーと照明をまとめる。
    /// </summary>
    private sealed class ElementLightBound {

        /// <summary>
        /// 属性色と位置を読むプレイヤーを取得する。
        /// </summary>
        internal required PlayerController Player { get; init; }
        /// <summary>
        /// プレイヤーの足元に置く照明を取得する。
        /// </summary>
        internal required PointLight Light { get; init; }

    }

}
