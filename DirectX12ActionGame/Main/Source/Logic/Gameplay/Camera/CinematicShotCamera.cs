using System.Numerics;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// ショットの並び（台本）を時刻に合わせて再生する演出のカメラ。各ショットの間は視点・注視点・画角を始点から終点へ滑らかに動かし、
/// ショットの境目は切り替えでつなぐ。視点と注視点はWorld・プレイヤー・ボスのどれかを基準に書ける。
/// </summary>
internal sealed class CinematicShotCamera : ICameraDirector {

    /// <summary>
    /// 再生するショットを時刻の順に保持する。
    /// </summary>
    private readonly IReadOnlyList<CinematicShot> _shots;
    /// <summary>
    /// プレイヤーの足元と水平の正面を返す関数を保持する。
    /// </summary>
    private readonly Func<(Vector3 Position, Vector3 Forward)> _player;
    /// <summary>
    /// ボスの位置と水平の正面を返す関数を保持する。
    /// </summary>
    private readonly Func<(Vector3 Position, Vector3 Forward)> _boss;
    /// <summary>
    /// プレイヤーとボス以外の基準（演出の座標系・ステージの中央・狙いの位置）の位置と正面を返す関数を保持する。無ければそれらの基準は使えない。
    /// </summary>
    private readonly Func<CinematicAnchor, (Vector3 Position, Vector3 Forward)>? _anchors;
    /// <summary>
    /// 指定された骨のWorld位置を返す関数を保持する。
    /// </summary>
    private readonly Func<CinematicShotPoint, Vector3>? _bonePosition;
    /// <summary>
    /// 揺れの乱れを作る位相を保持する。
    /// </summary>
    private float _shakePhase;
    /// <summary>
    /// 直前のEvaluateで加えた揺れの振幅を保持する。
    /// </summary>
    private float _shake;
    /// <summary>
    /// 前回評価した台本時刻を保持する。
    /// </summary>
    private float _previousTime = -1.0f;
    /// <summary>
    /// 台本時計が止まってからの実時間を保持する。
    /// </summary>
    private float _heldSeconds;

    /// <summary>
    /// 演出の開始からの秒数を取得または設定する。持ち主が毎Frame進める。
    /// </summary>
    internal float Time { get; set; }
    /// <summary>
    /// ショットの揺れに足す揺れの振幅（m）を取得または設定する。押下の手応えなど、台本の外から揺らす時に使う。持ち主が毎Frame減らす。
    /// </summary>
    internal float ExtraShake { get; set; }
    /// <summary>
    /// 直前のEvaluateで加えた揺れの振幅（m）を取得する。
    /// </summary>
    public float ShakeAmplitude => _shake;
    /// <summary>
    /// 台本で決めた構図をそのまま撮るため、壁や柱での押し出しは掛けない。
    /// </summary>
    public bool UsePositionConstraints => false;

    /// <summary>
    /// 台本と、基準にする相手の位置の取得方法を受け取る。
    /// </summary>
    /// <param name="shots">時刻の順に並んだショット</param>
    /// <param name="player">プレイヤーの足元と水平の正面を返す関数</param>
    /// <param name="boss">ボスの位置と水平の正面を返す関数</param>
    /// <param name="anchors">プレイヤーとボス以外の基準の位置と正面を返す関数。無ければnull</param>
    /// <param name="bonePosition">骨のWorld位置を返す関数。骨を使わない場合はnull</param>
    internal CinematicShotCamera(IReadOnlyList<CinematicShot> shots, Func<(Vector3 Position, Vector3 Forward)> player,
        Func<(Vector3 Position, Vector3 Forward)> boss, Func<CinematicAnchor, (Vector3 Position, Vector3 Forward)>? anchors = null,
        Func<CinematicShotPoint, Vector3>? bonePosition = null) {

        _shots = shots;
        _player = player;
        _boss = boss;
        _anchors = anchors;
        _bonePosition = bonePosition;

    }

    /// <summary>
    /// 今の時刻のショットから視点を求め、揺れを加える。
    /// </summary>
    /// <param name="deltaSeconds">このFrameの経過秒数</param>
    /// <returns>演出の視点</returns>
    public CameraView Evaluate(float deltaSeconds) {

        // 今の時刻を含む最後のショットを選び、その中の進みを端で速度0になる補間にする
        CinematicShot shot = _shots[0];
        foreach (CinematicShot candidate in _shots) {

            if (candidate.Start <= Time) {

                shot = candidate;

            }

        }
        float t = CinematicEasing.Apply(shot.Ease, (Time - shot.Start) / (shot.End - shot.Start));
        Vector3 eyeFrom = Resolve(shot.EyeFrom);
        Vector3 lookFrom = Resolve(shot.LookFrom);
        Vector3 eye = Along(eyeFrom, shot.EyePath, Resolve(shot.EyeTo), t);
        Vector3 look = Along(lookFrom, shot.LookPath, Resolve(shot.LookTo), t);
        _heldSeconds = Time == _previousTime ? _heldSeconds + deltaSeconds : 0.0f;
        _previousTime = Time;
        if (shot.HoldPushDistance > 0.0f && _heldSeconds > 0.0f) {

            Vector3 toward = look - eye;
            float distance = toward.Length();
            if (distance > 0.01f) {

                float push = shot.HoldPushDistance * (1.0f - MathF.Exp(-_heldSeconds / shot.HoldPushSeconds));
                eye += toward / distance * Math.Min(push, distance * 0.2f);

            }

        }
        float fieldOfView = float.Lerp(shot.FieldOfViewFrom, shot.FieldOfViewTo, t);
        if (shot.DollyZoom) {

            // 注視点の見かけの大きさが始点と同じになる距離へ置く（距離×tan(画角/2)を一定に保つ）
            float startDistance = Vector3.Distance(eyeFrom, lookFrom);
            float distance = startDistance * MathF.Tan(GameMath.DegreesToRadians(shot.FieldOfViewFrom) * 0.5f)
                / MathF.Tan(GameMath.DegreesToRadians(fieldOfView) * 0.5f);
            Vector3 away = eye - look;
            away = away.LengthSquared() > 0.000001f ? Vector3.Normalize(away) : Vector3.UnitZ;
            eye = look + away * distance;

        }

        // 揺れは遅れて始まり、決めた秒数で0へ弱まる。軸ごとに周期をずらして不規則に見せる
        float sinceShake = Time - shot.Start - shot.ShakeDelay;
        float shakeProgress = Math.Clamp((sinceShake + _heldSeconds) / shot.ShakeSeconds, 0.0f, 1.0f);
        _shake = (sinceShake >= 0.0f ? float.Lerp(shot.ShakeAmplitude, shot.ShakeEndAmplitude, shakeProgress) : 0.0f) + ExtraShake;
        _shakePhase += deltaSeconds * shot.ShakeFrequency * MathF.Tau;
        Vector3 shake = new Vector3(MathF.Sin(_shakePhase), MathF.Sin(_shakePhase * 1.31f + 1.7f), MathF.Sin(_shakePhase * 0.77f + 3.1f)) * _shake;
        return new CameraView(eye + shake, look + shake * 0.5f, fieldOfView);

    }

    /// <summary>
    /// 始点から終点へ、通る点を経由して進んだ位置を求める。通る点がなければ直線、あれば各点を通る滑らかな曲線（一様なCatmull-Rom）。
    /// </summary>
    /// <param name="from">始点</param>
    /// <param name="path">通る点の並び</param>
    /// <param name="to">終点</param>
    /// <param name="t">進んだ割合（0〜1）</param>
    /// <returns>位置</returns>
    private Vector3 Along(Vector3 from, List<CinematicShotPoint> path, Vector3 to, float t) {

        if (path.Count == 0) {

            return Vector3.Lerp(from, to, t);

        }

        // 区間の数は通る点の数＋1。端の区間は端の点を複製して接線を作る
        int segments = path.Count + 1;
        float scaled = Math.Clamp(t, 0.0f, 1.0f) * segments;
        int index = Math.Min((int)scaled, segments - 1);
        float local = scaled - index;
        Vector3 Point(int i) => i <= 0 ? from : i > path.Count ? to : Resolve(path[i - 1]);
        Vector3 p0 = Point(index - 1 < 0 ? 0 : index - 1), p1 = Point(index), p2 = Point(index + 1), p3 = Point(Math.Min(index + 2, segments));
        float l2 = local * local, l3 = l2 * local;
        return 0.5f * (2.0f * p1 + (p2 - p0) * local + (2.0f * p0 - 5.0f * p1 + 4.0f * p2 - p3) * l2 + (3.0f * p1 - p0 - 3.0f * p2 + p3) * l3);

    }
    /// <summary>
    /// 基準とずれから、点のWorld位置を求める。
    /// </summary>
    /// <param name="point">基準とずれ</param>
    /// <returns>World位置</returns>
    private Vector3 Resolve(CinematicShotPoint point) {

        Vector3 offset = new(point.Offset[0], point.Offset[1], point.Offset[2]);
        if (point.Anchor == CinematicAnchor.World) {

            return offset;

        }

        // 基準の水平の正面と右で、右・上・正面のずれをWorldへ直す
        (Vector3 origin, Vector3 forward) = point.Anchor switch {

            CinematicAnchor.Player => _player(),
            CinematicAnchor.Boss => _boss(),
            _ => _anchors?.Invoke(point.Anchor) ?? throw new InvalidDataException($"この演出では基準{point.Anchor}を使えません。")

        };
        if (point.Bone.Length > 0) {

            origin = _bonePosition?.Invoke(point) ?? throw new InvalidDataException("このカメラには骨の位置の取得先がありません。");

        }
        forward = GameMath.FlatDirection(forward, 0.000001f, Vector3.UnitZ);
        Vector3 right = GameMath.RightOf(forward);
        return origin + right * offset.X + Vector3.UnitY * offset.Y + forward * offset.Z;

    }

}
