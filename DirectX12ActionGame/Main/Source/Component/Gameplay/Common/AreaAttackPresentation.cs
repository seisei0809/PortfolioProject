using Seisei3DActionGame.Framework;
using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 周期攻撃の円形予告だけを描画する。不可視の攻撃判定は予告から独立させる。
/// </summary>
[SceneComponent("AreaAttackPresentation")]
public sealed class AreaAttackPresentation : Component {

    /// <summary>
    /// 予告の境界に使うMaterial参照を保持する。
    /// </summary>
    [SerializeField]
    private string outlineMaterial = string.Empty;
    /// <summary>
    /// 溜まっていく内側に使うMaterial参照を保持する。
    /// </summary>
    [SerializeField]
    private string fillMaterial = string.Empty;

    /// <summary>
    /// 予告の進行度と範囲の取得元を保持する。
    /// </summary>
    private PeriodicAreaAttack? attack;
    /// <summary>
    /// 表示が有効な場合だけ作る円の境界を保持する。
    /// </summary>
    private Decal? outline;
    /// <summary>
    /// 表示が有効な場合だけ作る円の内側を保持する。
    /// </summary>
    private Decal? fill;

    /// <summary>
    /// 攻撃の進行を参照する。
    /// </summary>
    public override void Start() {

        attack = GameObject.RequireComponent<PeriodicAreaAttack>("AreaAttackPresentationにはPeriodicAreaAttackが必要です。");
        SettingsValidation.Text(outlineMaterial, "AreaAttackPresentation.outlineMaterial");
        SettingsValidation.Text(fillMaterial, "AreaAttackPresentation.fillMaterial");

    }
    /// <summary>
    /// 固定した最大範囲の中を溜め、発生時に予告を消す。
    /// </summary>
    /// <param name="deltaSeconds">このFrameの秒数</param>
    public override void Update(float deltaSeconds) {

        if (attack is null) {

            return;

        }
        float progress = attack.WindupProgress;
        bool show = attack.Enabled && attack.GameObject.ActiveInHierarchy && progress > 0;
        if (show) {

            outline ??= new Decal(Core, Assets.LoadMaterial(outlineMaterial));
            fill ??= new Decal(Core, Assets.LoadMaterial(fillMaterial));
            Place(outline, attack.Radius);
            Place(fill, attack.Radius * Math.Max(progress, 0.05f));

        }
        SetVisible(show);

    }
    /// <summary>
    /// 判定と同じ中心と半径へ投影箱を合わせる。
    /// </summary>
    /// <param name="decal">配置する投影</param>
    /// <param name="radius">表示半径</param>
    private void Place(Decal decal, float radius) {

        var position = attack!.Origin;
        decal.Transform.Position = [position.X, position.Y + attack.Height * 0.5f, position.Z];
        decal.Transform.Scale = [radius * 2, attack.Height + 0.1f, radius * 2];

    }
    /// <summary>
    /// 作成済みの予告の表示を揃える。
    /// </summary>
    /// <param name="visible">表示するか</param>
    private void SetVisible(bool visible) {

        if (outline is not null) {

            outline.Visible = visible;

        }
        if (fill is not null) {

            fill.Visible = visible;

        }

    }
    /// <summary>
    /// 無効化で予告を残さない。
    /// </summary>
    /// <param name="active">実効Active状態</param>
    protected override void OnActiveStateChanged(bool active) {

        if (!active) {

            SetVisible(false);

        }

    }
    /// <summary>
    /// 所有する予告の投影を解放する。
    /// </summary>
    public override void OnDestroy() {

        outline?.Dispose();
        fill?.Dispose();

    }

}
