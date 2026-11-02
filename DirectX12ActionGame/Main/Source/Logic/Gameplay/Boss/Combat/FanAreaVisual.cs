using System.Numerics;
using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 円画像を判定の中心方向・開き角で切り出し、扇形の予告を更新する。
/// </summary>
internal sealed class FanAreaVisual : BossAreaVisual {

    /// <summary>
    /// 危険範囲の外周と両端を描く投影を保持する。
    /// </summary>
    private readonly Decal _outline;
    /// <summary>
    /// 判定時刻まで半径を広げる内側の投影を保持する。
    /// </summary>
    private readonly Decal[] _fills;

    /// <summary>
    /// 共有Materialから境界と塗りを準備し、判定の開き角を渡す。
    /// </summary>
    /// <param name="owner">表示を所有するボス</param>
    /// <param name="strike">判定の唯一の半径と開き角</param>
    /// <param name="style">境界と内側の共有Material</param>
    internal FanAreaVisual(BossController owner, StrikeTimelineEvent strike, BossAreaStyle style) : base(owner, strike) {

        try {

            _outline = CreateDecal(style.OutlineMaterial);
            _outline.Shape = DecalShape.Sector;
            _outline.SectorAngleDegrees = strike.Angle;
            _fills = Enumerable.Range(0, Math.Max(1, strike.FillLayers)).Select(_ => {

                Decal fill = CreateDecal(style.FillMaterial);
                fill.Shape = DecalShape.Sector;
                fill.SectorAngleDegrees = strike.Angle;
                return fill;

            }).ToArray();

        }
        catch {

            Dispose();
            throw;

        }

    }
    /// <summary>
    /// 判定方向を中心に扇を置き、塗りの半径だけを進行度で広げる。
    /// </summary>
    /// <param name="volume">判定と共通の位置と方向</param>
    /// <param name="fill">攻撃までの進行度</param>
    internal override void Update(in StrikeVolume volume, float fill) {

        Vector3 position = volume.Origin + Vector3.UnitY * Settings.FloorOffset;
        float diameter = Definition.Radius * 2;
        float inner = Settings.MinimumFill + (1 - Settings.MinimumFill) * fill;
        Place(_outline, position, GameMath.YawDegreesOf(volume.Forward), diameter, diameter);
        foreach (Decal layer in _fills) {

            Place(layer, position, GameMath.YawDegreesOf(volume.Forward), diameter * inner, diameter * inner);

        }

    }

}
