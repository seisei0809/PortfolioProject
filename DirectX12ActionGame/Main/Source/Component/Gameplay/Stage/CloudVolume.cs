using System.Numerics;
using Seisei3DActionGame.Framework;
using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// Sceneで指定した空間へ雲を描く。地形の深度を参照し、柱や回廊との前後関係を反映する。
/// </summary>
[SceneComponent("CloudVolume")]
public sealed class CloudVolume : Component {

    /// <summary>
    /// 雲の見た目を決めるMaterial JSONのPack内Pathを保持する。
    /// </summary>
    [SerializeField]
    private string material = string.Empty;
    /// <summary>
    /// 雲の層の下端の高さ（m）を保持する。
    /// </summary>
    [SerializeField]
    private float bottom = 0.0f;
    /// <summary>
    /// 雲の層の上端の高さ（m）を保持する。
    /// </summary>
    [SerializeField]
    private float top = 1.0f;
    /// <summary>
    /// 雲を置く外側の半径（m）を保持する。
    /// </summary>
    [SerializeField]
    private float radius = 60.0f;
    /// <summary>
    /// 視線を進める回数を保持する。多いほど滑らかだが重い。
    /// </summary>
    [SerializeField]
    private int steps = 24;

    /// <summary>
    /// 描画に使う投影を保持する。
    /// </summary>
    private Decal? decal;
    /// <summary>
    /// シェーダーへ渡す経過秒を保持する。
    /// </summary>
    private float elapsed;

    /// <summary>
    /// 設定を検証し、層を囲む投影を作って高さと半径をMaterialへ渡す。
    /// </summary>
    public override void Start() {

        SettingsValidation.Text(material, "CloudVolume.material");
        SettingsValidation.Require(float.IsFinite(bottom) && float.IsFinite(top) && top > bottom, "CloudVolume.top",
            "上端は下端より高い有限値にしてください。");
        SettingsValidation.Require(float.IsFinite(radius) && radius > 0.0f, "CloudVolume.radius", "正の数値を指定してください。");
        SettingsValidation.Require(steps > 0, "CloudVolume.steps", "1以上の整数を指定してください。");

        Material loaded = Assets.LoadMaterial(material);
        loaded.SetVector4(MaterialParameterNames.CustomVector2, new Vector4(bottom, top, radius, steps));
        decal = new Decal(Core, loaded);
        decal.Transform.Position = [0.0f, (bottom + top) * 0.5f, 0.0f];
        decal.Transform.Scale = [radius * 2.0f, top - bottom, radius * 2.0f];

    }
    /// <summary>
    /// Sceneの時間で経過秒を進め、雲を流す。
    /// </summary>
    /// <param name="deltaSeconds">Sceneの時間倍率と停止を反映した経過秒数</param>
    public override void Update(float deltaSeconds) {

        if (decal is null) {

            return;

        }
        elapsed += deltaSeconds;
        decal.Material.SetFloat(MaterialParameterNames.CustomFloat0, elapsed);

    }
    /// <summary>
    /// 有効・無効に合わせて雲の表示を切り替える。
    /// </summary>
    /// <param name="active">有効になった場合はtrue</param>
    protected override void OnActiveStateChanged(bool active) {

        if (decal is not null) {

            decal.Visible = active;

        }

    }
    /// <summary>
    /// 投影の登録を解除する。共有Materialは所有しない。
    /// </summary>
    public override void OnDestroy() {

        decal?.Dispose();
        decal = null;

    }

}
