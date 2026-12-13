using System.Numerics;
using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// せめぎあいの位置関係を保持する。ボスの足元とPlayerへ向かう水平な向きを記録し、接点・顔の位置と、闘技場の内側へのPlayerの収め方を求める。
/// </summary>
internal sealed class ClashGeometry {

    /// <summary>
    /// Playerを闘技場の端から離しておく余白（m）。
    /// </summary>
    private const float ArenaMargin = 1.0f;
    /// <summary>
    /// ボスの顔の骨が読めない時、狙い位置から顔までの上方向の距離（m）。
    /// </summary>
    private const float BossHeadFallbackHeight = 1.5f;
    /// <summary>
    /// 斧の骨が読めない時、接点を押し合いの距離のどこに置くかの割合。
    /// </summary>
    private const float ContactFallbackRatio = 0.5f;
    /// <summary>
    /// 妖精の流れの起点を、Playerの狙い位置からボス側へずらす距離（m）。
    /// </summary>
    private const float FairyStreamOriginOffset = 1.0f;
    /// <summary>
    /// ボスの足元のWorld位置を保持する。
    /// </summary>
    private Vector3 _bossFoot;
    /// <summary>
    /// ボスからPlayerへ向かう水平な単位ベクトルを保持する。
    /// </summary>
    private Vector3 _axis;

    /// <summary>
    /// ボスからPlayerへ向かう水平な単位ベクトルを取得する。
    /// </summary>
    internal Vector3 Axis => _axis;
    /// <summary>
    /// ボスの足元のWorld位置を取得する。
    /// </summary>
    internal Vector3 BossFoot => _bossFoot;
    /// <summary>
    /// ボスとPlayerの向きを決め、押し合いの接点の基準になる位置へPlayerを置く場所を求める。Playerの足元の高さはボスと同じにする。
    /// </summary>
    /// <param name="owner">ボス</param>
    /// <returns>Playerを置く位置</returns>
    internal Vector3 PlaceForClash(OrcBossController owner) {

        OrcQteSettings qte = owner.Encounter.Qte;
        _bossFoot = owner.Position;
        Vector3 direction = GameMath.FlatDirection(owner.Target.Position - _bossFoot, 1.0e-4f, owner.Forward);
        Vector3 spot = ClampToArena(owner, _bossFoot + direction * qte.ClashDistance);
        spot.Y = _bossFoot.Y;

        // 向きは実際に置く位置から決め、闘技場の内側へ寄せた時もボスの方を向くようにする。
        _axis = GameMath.FlatDirection(spot - _bossFoot, 1.0e-4f, direction);
        return spot;

    }
    /// <summary>
    /// 斧の実位置から接点を求める。骨が読めない時は足元から押し合いの距離の途中の高さで代用する。
    /// </summary>
    /// <param name="owner">ボス</param>
    /// <returns>接点のWorld位置</returns>
    internal Vector3 Contact(OrcBossController owner) {

        if (EffekseerSpawner.TryGetBoneWorldPosition(owner, owner.Profile.Model.AxeBone, out Vector3 axe)) {

            return axe;

        }

        OrcQteSettings qte = owner.Encounter.Qte;
        return _bossFoot + _axis * (qte.ClashDistance * ContactFallbackRatio) + Vector3.UnitY * qte.ContactHeight;

    }
    /// <summary>
    /// 妖精の流れの起点を求める。Playerの狙い位置から、ボス側へ少しずらした位置にする。
    /// </summary>
    /// <param name="owner">ボス</param>
    /// <returns>妖精の流れの起点のWorld位置</returns>
    internal Vector3 FairyStreamOrigin(OrcBossController owner) => owner.Target.AimPoint + _axis * FairyStreamOriginOffset;
    /// <summary>
    /// 接点から見てボスの方へ向く、Effectの回転（Euler角、度）を返す。Effectの+Zがボスの方を向く。
    /// </summary>
    /// <returns>Effectの回転</returns>
    internal Vector3 ToBossRotation() => new(0.0f, GameMath.YawDegreesOf(-_axis), 0.0f);
    /// <summary>
    /// ボスの顔のWorld位置を求める。骨が読めなければ狙い位置の少し上で代用する。
    /// </summary>
    /// <param name="owner">ボス</param>
    /// <returns>顔のWorld位置</returns>
    internal static Vector3 BossHead(OrcBossController owner) => EffekseerSpawner.TryGetBoneWorldPosition(owner,
        owner.Profile.Model.FaceBone, out Vector3 head) ? head : owner.AimPoint + Vector3.UnitY * BossHeadFallbackHeight;
    /// <summary>
    /// Playerの頭の骨へ顔の注視位置を合わせる。骨が取得できない間は狙い位置を使う。
    /// </summary>
    /// <param name="owner">ボス</param>
    /// <returns>顔のWorld位置</returns>
    internal static Vector3 PlayerHead(OrcBossController owner) => (EffekseerSpawner.TryGetBoneWorldPosition(owner.Target,
        owner.Encounter.Qte.PlayerFaceBone,
        out Vector3 head) ? head : owner.Target.AimPoint) + Vector3.UnitY * owner.Encounter.Qte.PlayerFaceOffsetY;

    /// <summary>
    /// 闘技場の配置用の半径から余白を引き、位置をその円の内側へ収める。
    /// </summary>
    /// <param name="owner">ボス</param>
    /// <param name="position">収めたい位置</param>
    /// <returns>闘技場の内側の位置</returns>
    internal static Vector3 ClampToArena(OrcBossController owner, Vector3 position) {

        Vector3 center = owner.Stage.CenterPosition;
        float radius = owner.Stage.PlacementRadius - ArenaMargin;
        Vector3 flat = GameMath.Flat(position - center);
        if (radius <= 0.0f || flat.Length() <= radius) {

            return position;

        }

        Vector3 inside = center + Vector3.Normalize(flat) * radius;
        return new Vector3(inside.X, position.Y, inside.Z);

    }

}
