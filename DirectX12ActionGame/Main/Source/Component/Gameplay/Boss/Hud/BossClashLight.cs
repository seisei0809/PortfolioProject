using System.Numerics;
using Seisei3DActionGame.Framework;
using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// せめぎあいの白い火花と同じ接点へポイントライトを置く。
/// </summary>
[SceneComponent("BossClashLight")]
public sealed class BossClashLight : Component {

    /// <summary>
    /// 接点の取得先となるボスを保持する。
    /// </summary>
    [SerializeField]
    private GameObject? boss = null;

    /// <summary>
    /// OnStart時に解決した表示部品をまとめて保持する。
    /// </summary>
    private ClashLightBound? _bound;

    /// <summary>
    /// 接点と照明の参照を検証する。
    /// </summary>
    public override void Start() {

        BossController bossController = boss.RequireComponent<BossController>("BossClashLight.boss requires BossController.");
        PointLight light = GameObject.RequireComponent<PointLight>("BossClashLight requires PointLight.");
        light.Enabled = false;
        _bound = new ClashLightBound { Boss = bossController, Light = light };

    }
    /// <summary>
    /// Native Animation後の接点を使い、押し合い中だけ光を有効にする。
    /// </summary>
    /// <param name="deltaSeconds">実時間</param>
    public override void LateUpdate(float deltaSeconds) {

        if (_bound is not { } bound) {

            return;

        }

        Vector3? contact = bound.Boss.ClashContact;
        bound.Light.Enabled = bound.Boss.Enabled && bound.Boss.GameObject.Active && contact.HasValue;
        if (contact.HasValue) {

            Vector3 point = contact.Value;
            GameObject.Transform.Position = [point.X, point.Y, point.Z];

        }

    }

    /// <summary>
    /// 無効化した追従部品の照明を止める。
    /// </summary>
    /// <param name="active">追従部品が有効か</param>
    protected override void OnActiveStateChanged(bool active) {

        if (!active && _bound is { } bound) {

            bound.Light.Enabled = false;

        }

    }

    /// <summary>
    /// OnStart時に解決したボスと照明をまとめる。
    /// </summary>
    private sealed class ClashLightBound {

        /// <summary>
        /// 接点を持つボスを取得する。
        /// </summary>
        internal required BossController Boss { get; init; }
        /// <summary>
        /// 押し合い中だけ点ける照明を取得する。
        /// </summary>
        internal required PointLight Light { get; init; }

    }

}
