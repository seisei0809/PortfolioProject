using System.Numerics;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// Lock-on中、Playerの後ろに壁があった時だけ後ろ向きを水平に回し、壁に沿って敵の反対側へ回り込む。
/// 回り込み角は目標へ指数関数的に近づけ、左右の切替はヒステリシスで揺らさない。
/// </summary>
internal sealed class LockOnWallSwing {

    /// <summary>
    /// 回り込みの調整値を保持する。
    /// </summary>
    private readonly LockOnWallSwingSettings _settings;
    /// <summary>
    /// 壁までの空き距離を測る部品を保持する。
    /// </summary>
    private readonly CameraObstruction _obstruction;
    /// <summary>
    /// 現在の回り込み角（度）を保持する。正の値は後ろ向きを右へ回した状態。
    /// </summary>
    private float _angle;
    /// <summary>
    /// 今回り込んでいる側を保持する。+1は正の角度側、-1は負の角度側。
    /// </summary>
    private int _side = 1;

    /// <summary>
    /// 調整値と壁の判定部品を受け取って保持する。
    /// </summary>
    /// <param name = "settings">回り込みの調整値</param>
    /// <param name = "obstruction">壁までの空き距離を測る部品</param>
    internal LockOnWallSwing(LockOnWallSwingSettings settings, CameraObstruction obstruction) {

        _settings = settings;
        _obstruction = obstruction;

    }
    /// <summary>
    /// 回り込み角を0へ戻す。ロック解除・再戦・視点の初期化で使う。
    /// </summary>
    internal void Reset() {

        _angle = 0.0f;
        _side = 1;

    }
    /// <summary>
    /// 後ろ向きに必要な空きを確保できるよう、壁に沿って回した後ろ向きを求める。壁がなければ回さない。
    /// </summary>
    /// <param name = "pivot">Playerの注視基準のWorld座標</param>
    /// <param name = "back">Playerから見て敵と反対側へ向く水平な単位ベクトル</param>
    /// <param name = "requiredDistance">Cameraを置くために後ろへ空いていてほしい距離</param>
    /// <param name = "reachDistance">壁を調べる最大距離。これより遠い壁は無視する</param>
    /// <param name = "deltaSeconds">このFrameで進める実時間の秒数</param>
    /// <returns>回り込み角を反映した後ろ向きの水平な単位ベクトル</returns>
    internal Vector3 Apply(Vector3 pivot, Vector3 back, float requiredDistance, float reachDistance, float deltaSeconds) {

        if (back.LengthSquared() <= float.Epsilon) {

            return back;

        }

        float reach = MathF.Max(reachDistance, requiredDistance);
        float target = ChooseTarget(pivot, back, requiredDistance, reach);
        // 目標の回り込み角へ、Frame Rateに依存しない速さで近づける。
        _angle += (target - _angle) * GameMath.ExpBlend(_settings.Sharpness, deltaSeconds);
        return Rotate(back, _angle);

    }
    /// <summary>
    /// 後ろに必要な空きがあるかを調べ、なければ今の側と反対側から回り込み角の目標を選ぶ。
    /// </summary>
    /// <param name = "pivot">Playerの注視基準のWorld座標</param>
    /// <param name = "back">回す前の後ろ向きの水平な単位ベクトル</param>
    /// <param name = "requiredDistance">後ろに空いていてほしい距離</param>
    /// <param name = "reach">壁を調べる最大距離</param>
    /// <returns>目標の回り込み角（度）</returns>
    private float ChooseTarget(Vector3 pivot, Vector3 back, float requiredDistance, float reach) {

        float zeroFree = FreeDistance(pivot, back, 0.0f, reach);
        // 後ろに十分な空きがあれば回り込まない。
        if (zeroFree >= requiredDistance) {

            return 0.0f;

        }

        // 今回り込んでいる側と反対側のそれぞれで、空きを確保できる最小の角度か、空きが最大の角度を求める。
        SideCandidate preferred = SearchSide(pivot, back, _side, requiredDistance, reach, zeroFree);
        SideCandidate opposite = SearchSide(pivot, back, -_side, requiredDistance, reach, zeroFree);
        // 今の側の空きが必要距離の一定割合以上ある間は、反対側があっても切り替えない。
        if (preferred.Free >= requiredDistance * _settings.SwitchGateRatio) {

            return preferred.Angle;

        }

        // 今の側の空きが足りなくなった時だけ、反対側の空きが設定値以上多ければ切り替える。
        bool switchSide = opposite.Free - preferred.Free >= _settings.SideHysteresis;
        if (!switchSide) {

            return preferred.Angle;

        }

        _side = -_side;
        return opposite.Angle;

    }
    /// <summary>
    /// 指定した側で、刻み角ごとに空きを調べ、空きを確保できる最小の角度か、空きが最大の角度を返す。
    /// </summary>
    /// <param name = "pivot">Playerの注視基準のWorld座標</param>
    /// <param name = "back">回す前の後ろ向きの水平な単位ベクトル</param>
    /// <param name = "side">調べる側。+1または-1</param>
    /// <param name = "requiredDistance">後ろに空いていてほしい距離</param>
    /// <param name = "reach">壁を調べる最大距離</param>
    /// <param name = "zeroFree">回り込まない時の空き距離</param>
    /// <returns>その側の候補</returns>
    private SideCandidate SearchSide(Vector3 pivot, Vector3 back, int side, float requiredDistance, float reach, float zeroFree) {

        SideCandidate best = new(0.0f, zeroFree, false);
        int count = (int)MathF.Floor(_settings.MaxDegrees / _settings.StepDegrees + 1.0e-4f);
        for (int index = 1; index <= count; ++index) {

            float angle = side * index * _settings.StepDegrees;
            float free = FreeDistance(pivot, back, angle, reach);
            if (free >= requiredDistance) {

                return new SideCandidate(angle, free, true);

            }

            if (free > best.Free) {

                best = new SideCandidate(angle, free, false);

            }

        }

        return best;

    }
    /// <summary>
    /// 指定した角度へ回した後ろ向きで、壁までの空き距離を求める。壁がなければ調べた最大距離を返す。
    /// </summary>
    /// <param name = "pivot">Playerの注視基準のWorld座標</param>
    /// <param name = "back">回す前の後ろ向きの水平な単位ベクトル</param>
    /// <param name = "angle">回す角度（度）</param>
    /// <param name = "reach">壁を調べる最大距離</param>
    /// <returns>壁までの空き距離</returns>
    private float FreeDistance(Vector3 pivot, Vector3 back, float angle, float reach) {

        Vector3 direction = Rotate(back, angle);
        return _obstruction.TryMeasure(pivot, direction, reach, out float distance) ? distance : reach;

    }
    /// <summary>
    /// 水平な向きをY軸まわりに回す。正の角度は後ろ向きを右へ回す。
    /// </summary>
    /// <param name = "direction">回す水平な単位ベクトル</param>
    /// <param name = "degrees">回す角度（度）</param>
    /// <returns>回した後の水平な単位ベクトル</returns>
    private static Vector3 Rotate(Vector3 direction, float degrees) {

        float radians = GameMath.DegreesToRadians(degrees);
        float cos = MathF.Cos(radians);
        float sin = MathF.Sin(radians);
        return Vector3.Normalize(new Vector3(direction.X * cos + direction.Z * sin, 0.0f, -direction.X * sin + direction.Z * cos));

    }

    // 片側の探索結果。Angleは回す角度（度）、Freeは壁までの空き距離、Fitsは必要な空きを確保できたかを表す。
    private readonly record struct SideCandidate(float Angle, float Free, bool Fits);

}

/// <summary>
/// Lock-on時の壁沿いの回り込みの調整値。PlayerCameraRigのSerialize項目から作る。
/// </summary>
internal sealed record LockOnWallSwingSettings {

    /// <summary>
    /// 回り込み角の最大値（度）を取得する。
    /// </summary>
    internal required float MaxDegrees { get; init; }
    /// <summary>
    /// 回り込み角を探す刻み（度）を取得する。
    /// </summary>
    internal required float StepDegrees { get; init; }
    /// <summary>
    /// 回り込み角を目標へ近づける速さを取得する。大きいほど速い。
    /// </summary>
    internal required float Sharpness { get; init; }
    /// <summary>
    /// 反対側へ切り替えるために必要な、空き距離の差（m）を取得する。
    /// </summary>
    internal required float SideHysteresis { get; init; }
    /// <summary>
    /// 今の側の空きが必要距離の何割以上あれば、左右の切替を行わないかを取得する。
    /// </summary>
    internal required float SwitchGateRatio { get; init; }

}
