using System.Numerics;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 押し合いの間、Playerの妖精を接点へ流し込む。入力の瞬間は接点の周りの半径を縮め、接点へ突っ込む動きにする。
/// </summary>
internal sealed class ClashFairyFlow {

    /// <summary>
    /// 押し合いに参加させる妖精を保持する。
    /// </summary>
    private List<FairyCompanion> _fairies = [];

    /// <summary>
    /// 押し合いの開始時に、Sceneの妖精を集めて参加させる。
    /// </summary>
    /// <param name="owner">ボス</param>
    internal void Begin(OrcBossController owner) => _fairies = owner.Scene.GetComponents<FairyCompanion>()
        .Where(fairy => fairy.Owner == owner.Player.GameObject).OrderBy(fairy => fairy.Slot).ToList();
    /// <summary>
    /// 参加中の妖精を、接点へ流れ込む向きと半径へ合わせる。
    /// </summary>
    /// <param name="owner">ボス</param>
    /// <param name="geometry">押し合いの位置関係</param>
    /// <param name="pulse">入力の押し込み演出の強さ（0から1）</param>
    internal void Gather(OrcBossController owner, ClashGeometry geometry, float pulse) {

        OrcQteSettings qte = owner.Encounter.Qte;
        Vector3 contact = geometry.Contact(owner);
        float radiusScale = qte.FairyGatherRadiusScale * (1.0f - (1.0f - qte.FairyPressRadiusScale) * pulse);
        Vector3 origin = geometry.FairyStreamOrigin(owner);
        foreach (FairyCompanion fairy in _fairies) {

            fairy.GatherIntoStream(origin, contact, qte.FairyStreamSeconds, radiusScale);

        }

    }
    /// <summary>
    /// 参加させた妖精を通常の周回へ戻す。
    /// </summary>
    internal void Release() {

        foreach (FairyCompanion fairy in _fairies) {

            fairy.ReleaseGather();

        }

    }

}
