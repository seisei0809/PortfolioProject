namespace Seisei3DActionGame.Rendering;

/// <summary>
/// 画面全体に掛ける効果のMaterialを、掛ける順に保持する一覧。再生する側が加え・除き、描画パイプラインが読んでBlitで重ねる。
/// </summary>
public sealed class ScreenEffectStack {

    /// <summary>
    /// 掛ける順のMaterialを保持する。
    /// </summary>
    private readonly List<Material> _materials = new();

    /// <summary>
    /// 掛けるMaterialの数を取得する。
    /// </summary>
    public int Count => _materials.Count;
    /// <summary>
    /// 指定の順番のMaterialを取得する。
    /// </summary>
    /// <param name="index">順番</param>
    public Material this[int index] => _materials[index];

    /// <summary>
    /// Materialを最後に加える。
    /// </summary>
    /// <param name="material">加えるMaterial（PrepareForFullscreen済み）</param>
    public void Add(Material material) {

        ArgumentNullException.ThrowIfNull(material);
        _materials.Add(material);

    }
    /// <summary>
    /// Materialを1つ除く。無ければ何もしない。
    /// </summary>
    /// <param name="material">除くMaterial</param>
    public void Remove(Material material) => _materials.Remove(material);

}
