using System.Numerics;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 1回の演出の座標系（原点・正面・開始時の位置）と、基準の種類から位置と向きを求める処理。
/// 基準の種類ごとの求め方を登録表に持ち、使う側は種類で分岐しない。
/// </summary>
internal sealed class DragonCinematicStage {

    /// <summary>
    /// エフェクト・音の基準ごとに、骨の名前から位置と水平の正面を返す関数を保持する。
    /// </summary>
    private readonly Dictionary<CinematicCueAnchor, Func<string, (Vector3 Position, Vector3 Forward)>> _cueAnchors;
    /// <summary>
    /// 経路の基準ごとの原点を返す関数を保持する。
    /// </summary>
    private readonly Dictionary<CinematicPathAnchor, Func<Vector3>> _pathOrigins;

    /// <summary>
    /// 演出のボスを取得する。
    /// </summary>
    internal BossController Boss { get; }
    /// <summary>
    /// 演出のプレイヤーを取得する。
    /// </summary>
    internal PlayerController Player => Boss.Player;
    /// <summary>
    /// 演出の座標系の原点を取得する。
    /// </summary>
    internal Vector3 FrameOrigin { get; }
    /// <summary>
    /// 演出の座標系の正面を取得する。
    /// </summary>
    internal Vector3 FrameForward { get; }
    /// <summary>
    /// 開始時のドラゴンの位置を取得する。
    /// </summary>
    internal Vector3 DragonStart { get; }
    /// <summary>
    /// 開始時のプレイヤーの足元を取得する。
    /// </summary>
    internal Vector3 PlayerStart { get; }

    /// <summary>
    /// 開始時の両者の位置から座標系を決め、基準の求め方を登録する。
    /// </summary>
    /// <param name="boss">演出のボス</param>
    /// <param name="frameForward">座標系の正面。nullならプレイヤーからドラゴンへの水平の向き</param>
    /// <param name="frameOrigin">座標系の原点。nullなら開始時のプレイヤーの足元</param>
    internal DragonCinematicStage(BossController boss, Vector3? frameForward, Vector3? frameOrigin) {

        Boss = boss;
        PlayerStart = Player.Position;
        FrameOrigin = frameOrigin ?? PlayerStart;
        DragonStart = boss.Position;
        FrameForward = frameForward ?? GameMath.FlatDirection(boss.Position - Player.Position, 1.0e-3f, Player.Forward);
        _cueAnchors = new() {

            [CinematicCueAnchor.World] = _ => (Vector3.Zero, Vector3.UnitZ),
            [CinematicCueAnchor.Frame] = _ => (FrameOrigin, FrameForward),
            [CinematicCueAnchor.Center] = _ => (Vector3.Zero, FrameForward),
            [CinematicCueAnchor.Dragon] = _ => (Boss.Position, Boss.Forward),
            [CinematicCueAnchor.DragonAim] = _ => (Boss.AimPoint, Boss.Forward),
            [CinematicCueAnchor.DragonBone] = bone => (Bone(Boss, bone), Boss.Forward),
            [CinematicCueAnchor.Player] = _ => (Player.Position, Player.Forward),
            [CinematicCueAnchor.PlayerAim] = _ => (Player.AimPoint, Player.Forward),
            [CinematicCueAnchor.PlayerBone] = bone => (Bone(Player, bone), Player.Forward)

        };
        _pathOrigins = new() {

            [CinematicPathAnchor.World] = () => Vector3.Zero,
            [CinematicPathAnchor.Frame] = () => FrameOrigin,
            [CinematicPathAnchor.Player] = () => PlayerStart,
            [CinematicPathAnchor.Dragon] = () => DragonStart,
            [CinematicPathAnchor.Center] = () => Vector3.Zero,
            [CinematicPathAnchor.Outward] = () => Vector3.Zero

        };

    }
    /// <summary>
    /// 基準とずれから、置く位置と水平の正面を求める。Worldの基準はずれをWorld座標そのものとして扱う。
    /// </summary>
    /// <param name="anchor">基準の種類</param>
    /// <param name="bone">骨を基準にする時の骨の名前</param>
    /// <param name="offset">基準の右・上・正面のずれ</param>
    /// <returns>位置と水平の正面</returns>
    internal (Vector3 Position, Vector3 Forward) Place(CinematicCueAnchor anchor, string bone, IReadOnlyList<float> offset) {

        (Vector3 origin, Vector3 forward) = _cueAnchors[anchor](bone);
        return (Local(origin, forward, offset), forward);

    }
    /// <summary>
    /// 基準の位置だけを返す。音を鳴らす位置などに使う。
    /// </summary>
    /// <param name="anchor">基準の種類</param>
    /// <returns>World位置</returns>
    internal Vector3 Point(CinematicCueAnchor anchor) => _cueAnchors[anchor](string.Empty).Position;
    /// <summary>
    /// カメラの拡張の基準（Frame / Center / BossAim / PlayerAim）の位置と正面を返す。
    /// </summary>
    /// <param name="anchor">基準</param>
    /// <returns>位置と水平の正面</returns>
    internal (Vector3 Position, Vector3 Forward) CameraAnchor(CinematicAnchor anchor) => anchor switch {

        CinematicAnchor.Frame => _cueAnchors[CinematicCueAnchor.Frame](string.Empty),
        CinematicAnchor.Center => _cueAnchors[CinematicCueAnchor.Center](string.Empty),
        CinematicAnchor.BossAim => _cueAnchors[CinematicCueAnchor.DragonAim](string.Empty),
        CinematicAnchor.PlayerAim => _cueAnchors[CinematicCueAnchor.PlayerAim](string.Empty),
        _ => throw new InvalidDataException($"この演出では基準{anchor}を使えません。")

    };
    /// <summary>
    /// カメラの点が指す骨のWorld位置を返す。
    /// </summary>
    /// <param name="point">骨を指定したカメラの点</param>
    /// <returns>World位置</returns>
    internal Vector3 CameraBone(CinematicShotPoint point) => Bone(point.Anchor == CinematicAnchor.Player ? Player : Boss, point.Bone);
    /// <summary>
    /// 経路の点を、基準からWorldの位置と向きへ直した点の並びにする。
    /// </summary>
    /// <param name="keys">台本の経路の点</param>
    /// <returns>World座標の点の並び</returns>
    internal List<DragonFlightKey> ResolvePath(List<DragonFlightKey> keys) {

        float frameYaw = GameMath.YawDegreesOf(FrameForward);
        List<DragonFlightKey> resolved = new(keys.Count);
        Vector3 previous = FrameOrigin;
        Vector3? outward = null;
        foreach (DragonFlightKey key in keys) {

            // 外向きの点は中央から直前の点への水平の向きを正面にする。続く点は最初に決めた向きを使い、一直線に外へ進める。
            outward = key.Anchor == CinematicPathAnchor.Outward ? outward ?? GameMath.FlatDirection(previous, 1.0e-3f, FrameForward) : null;
            bool world = key.Anchor == CinematicPathAnchor.World;
            Vector3 position = world ? new Vector3(key.Position[0], key.Position[1], key.Position[2])
                : Local(_pathOrigins[key.Anchor](), outward ?? FrameForward, key.Position);
            previous = position;
            resolved.Add(new DragonFlightKey() { Time = key.Time, Position = [position.X, position.Y, position.Z], Yaw = world ? key.Yaw : key.Yaw + frameYaw,
                Pitch = key.Pitch, Roll = key.Roll, Cut = key.Cut });

        }

        return resolved;

    }
    /// <summary>
    /// 基準の右・上・正面のずれをWorldへ直す。
    /// </summary>
    /// <param name="origin">基準の位置</param>
    /// <param name="forward">基準の水平の正面</param>
    /// <param name="offset">右・上・正面のずれ</param>
    /// <returns>World位置</returns>
    internal static Vector3 Local(Vector3 origin, Vector3 forward, IReadOnlyList<float> offset) => origin + GameMath.RightOf(forward) * offset[0]
        + Vector3.UnitY * offset[1] + forward * offset[2];

    /// <summary>
    /// 骨のWorld位置を返す。見つからなければCharacterの狙いの位置。
    /// </summary>
    /// <param name="owner">骨を持つCharacter</param>
    /// <param name="bone">骨の名前</param>
    /// <returns>World位置</returns>
    private static Vector3 Bone(Character owner, string bone) => EffekseerSpawner.TryGetBoneWorldPosition(owner, bone, out Vector3 position) ? position : owner.AimPoint;

}
