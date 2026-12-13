using System.Text.Json;
using System.Text.Json.Serialization;

namespace Seisei3DActionGame.Framework;

/// <summary>
/// GameLayersのビットの組。設定（JSON）では数値か、名前1つ、名前の配列で書ける（例：1、"Environment"、["PlayerAttack", "EnemyHurtbox"]）。
/// 物理の当たり判定のレイヤー・Mask、描画のレイヤーで共通に使う。
/// </summary>
[JsonConverter(typeof(LayerMaskJsonConverter))]
public readonly record struct LayerMask(uint Bits) {

    /// <summary>
    /// ビットの組へ変換する。
    /// </summary>
    /// <param name="mask">変換する組</param>
    public static implicit operator uint(LayerMask mask) => mask.Bits;
    /// <summary>
    /// ビットの組から作る。
    /// </summary>
    /// <param name="bits">ビットの組</param>
    public static implicit operator LayerMask(uint bits) => new(bits);
    /// <summary>
    /// 名前の一覧から作る。空の一覧は誤りにする。
    /// </summary>
    /// <param name="names">レイヤーの名前</param>
    /// <returns>ビットの組</returns>
    public static LayerMask FromNames(IEnumerable<string> names) {

        uint bits = 0;
        int count = 0;
        foreach (string name in names) {

            bits |= GameLayers.FromName(name);
            ++count;

        }
        return count > 0 ? new LayerMask(bits) : throw new InvalidDataException("レイヤーには1つ以上の名前を指定してください。");

    }
    /// <summary>
    /// 物理の当たり判定で使えるビットだけでできているかを返す。
    /// </summary>
    public bool IsPhysicsValid => (Bits & ~GameLayers.PhysicsAll) == 0;

}
