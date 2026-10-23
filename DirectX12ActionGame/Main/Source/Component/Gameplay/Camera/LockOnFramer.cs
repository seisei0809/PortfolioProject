using System.Numerics;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// Lock-on中のCameraの位置と向きを決める。Playerの後ろ・右上から敵を見る構図を基本に、
/// 収まらない時は後ろへ引き、壁と敵の体を避ける。
/// </summary>
internal sealed class LockOnFramer {

    /// <summary>
    /// 後ろへ引く距離を探す二分探索の反復回数を保持する。
    /// </summary>
    private const int SearchStepCount = 10;
    /// <summary>
    /// 縦横比が取れない時に使う画面の縦横比を保持する。
    /// </summary>
    private const float DefaultAspectRatio = 16.0f / 9.0f;
    /// <summary>
    /// Lock-on構図の調整値を保持する。
    /// </summary>
    private readonly LockOnSettings _settings;
    /// <summary>
    /// 壁の手前への寄せ込みを担当する部品を保持する。
    /// </summary>
    private readonly CameraObstruction _obstruction;
    /// <summary>
    /// 敵の体の判定と余白を担当する部品を保持する。
    /// </summary>
    private readonly CameraBodyClearance _bodies;
    /// <summary>
    /// 演出を加える前の縦画角（度）を保持する。
    /// </summary>
    private readonly float _baseFieldOfView;
    /// <summary>
    /// Lock-on中にPlayerから見て敵と反対側へ向く水平な単位ベクトルを保持する。敵が真上に来た時の向きの保持に使う。
    /// </summary>
    private Vector3 _lockBack = Vector3.Zero;
    /// <summary>
    /// 後ろに壁があった時に、壁に沿って敵の反対側へ回り込む角度を担当する部品を保持する。
    /// </summary>
    private readonly LockOnWallSwing _wallSwing;

    /// <summary>
    /// 調整値と判定の部品を受け取って保持する。
    /// </summary>
    /// <param name = "settings">Lock-on構図の調整値</param>
    /// <param name = "obstruction">壁の手前への寄せ込みを担当する部品</param>
    /// <param name = "bodies">敵の体の判定を担当する部品</param>
    /// <param name = "baseFieldOfView">演出を加える前の縦画角（度）</param>
    /// <param name = "clientSize">描画領域の幅と高さ（ピクセル）を返す処理</param>
    internal LockOnFramer(LockOnSettings settings, CameraObstruction obstruction, CameraBodyClearance bodies, float baseFieldOfView, Func<(uint Width, uint Height)> clientSize) {

        _settings = settings;
        _clientSize = clientSize;
        _obstruction = obstruction;
        _bodies = bodies;
        _baseFieldOfView = baseFieldOfView;
        _wallSwing = new LockOnWallSwing(settings.WallSwing, obstruction);

    }
    /// <summary>
    /// 後ろ向きの記録と壁の回り込みを消す。再戦や視点の初期化で使う。
    /// </summary>
    internal void Reset() {

        _lockBack = Vector3.Zero;
        _wallSwing.Reset();

    }
    /// <summary>
    /// Lock-onを外した時に、壁の回り込み角だけを0へ戻す。後ろ向きの記録は残す。
    /// </summary>
    internal void ReleaseWallSwing() => _wallSwing.Reset();
    /// <summary>
    /// 記録した後ろ向きがあればそれを、なければ指定した向きを返す。体の真上にいる時に押し出す向きとして使う。
    /// </summary>
    /// <param name = "fallback">記録がない時に使う水平な向き</param>
    /// <returns>記録した後ろ向き、または指定した向き</returns>
    internal Vector3 BackOr(Vector3 fallback) => _lockBack != Vector3.Zero ? _lockBack : fallback;
    /// <summary>
    /// Lock-on中のCameraの希望位置と向きを求める。敵が真上や真横にいる間は後ろ向きを保つ。
    /// </summary>
    /// <param name = "pivot">Playerの注視基準のWorld座標</param>
    /// <param name = "target">Lock-onしている敵</param>
    /// <param name = "playerForward">Playerの正面の単位ベクトル。後ろ向きが決められない時だけ使う</param>
    /// <param name = "deltaSeconds">このFrameで進める実時間の秒数</param>
    /// <returns>Cameraの位置、Yaw、Pitch</returns>
    internal (Vector3 Position, float Yaw, float Pitch) Frame(Vector3 pivot, Character target, Vector3 playerForward, float deltaSeconds) {

        Vector3 aim = target.AimPoint;
        Vector3 back = GameMath.Flat(pivot - aim);
        // 敵がほぼ真上や真横にいる間は向きが急に回らないよう、直前の後ろ向きを保つ。
        if (back.Length() >= _settings.MinHorizontal) {

            _lockBack = TurnBack(Vector3.Normalize(back), deltaSeconds);

        }
        else if (_lockBack == Vector3.Zero) {

            _lockBack = back.LengthSquared() > float.Epsilon ? Vector3.Normalize(back) : -playerForward;

        }

        // 後ろに壁があれば、壁に沿って敵の反対側へ回り込んだ向きで構図を決める。
        (float requiredDistance, float reachDistance) = WallDistances();
        Vector3 swungBack = _wallSwing.Apply(pivot, _lockBack, requiredDistance, reachDistance, deltaSeconds);
        return FrameLockOn(pivot, aim, swungBack, target);

    }
    /// <summary>
    /// 追従の途中でも、Playerが画角の内側に残るよう視線を寄せる。
    /// </summary>
    /// <param name = "cameraPosition">Cameraの現在のWorld座標</param>
    /// <param name = "pivot">Playerの注視基準のWorld座標</param>
    /// <param name = "yaw">寄せる前のYaw（degree）</param>
    /// <param name = "pitch">寄せる前のPitch（degree）</param>
    /// <returns>Playerが画角内へ残るよう寄せたYaw、Pitch（degree）</returns>
    internal (float Yaw, float Pitch) KeepPlayerInFrame(Vector3 cameraPosition, Vector3 pivot, float yaw, float pitch) {

        (float halfHorizontal, float halfVertical) = FrameHalfAngles();
        (float yawToPlayer, float pitchToPlayer) = CameraAngles.LookAngles(pivot - cameraPosition);
        return CameraAngles.ClampToward(yaw, pitch, yawToPlayer, pitchToPlayer, halfHorizontal, halfVertical);

    }

    /// <summary>
    /// 描画領域の幅と高さ（ピクセル）を返す処理を保持する。
    /// </summary>
    private readonly Func<(uint Width, uint Height)> _clientSize;
    /// <summary>
    /// Lock-on時のCameraの位置と向きを決める。敵が高く跳んでいる、遠い、または体が大きく近いなどでPlayerと敵が同じ画角へ収まらない時は、収まるまで後ろへ引いて上へ上げる。
    /// 壁が後ろにあって引けない時も上へ逃がさず、壁の手前で止める。Cameraは敵の体の中へ入らない。収まらない場合は、Playerが必ず画角の内側に残るよう視線を寄せる。
    /// </summary>
    /// <param name = "pivot">Playerの注視基準のWorld座標</param>
    /// <param name = "aim">敵の狙い位置のWorld座標</param>
    /// <param name = "back">Playerから見て敵と反対側へ向く水平な単位ベクトル</param>
    /// <param name = "target">Lock-onしている敵。体の半径と高さを構図に使う</param>
    /// <returns>Cameraの位置、Yaw、Pitch</returns>
    private (Vector3 Position, float Yaw, float Pitch) FrameLockOn(Vector3 pivot, Vector3 aim, Vector3 back, Character target) {

        Vector3 right = GameMath.LeftOf(back);
        (float halfHorizontal, float halfVertical) = FrameHalfAngles();
        (Vector3 bodyBase, float bodyRadius, float bodyTop) = CameraBodyClearance.BodyOf(target);
        Vector3 head = bodyBase + Vector3.UnitY * bodyTop;
        // 壁で手前へ寄せた後の位置で判定するため、後ろへ引いても壁際では距離が増えない。上へ上げる量は壁で寄せた後の位置へ足す。
        Vector3 PositionAt(float pull, float lift) => _obstruction.Resolve(pivot, pivot + back * (_settings.Distance + pull) + right * _settings.Side + Vector3.UnitY * (_settings.Height + pull * _settings.HeightPerPull)) + Vector3.UnitY * lift;
        // 敵の体の中にいる、またはPlayerと敵の頭が画角からはみ出す時にtrue。はみ出しは視線を敵の狙い位置へ向けた時の角度で判定する。
        bool Bad(float pull, float lift) {

            Vector3 position = PositionAt(pull, lift);
            Vector3 fromBody = CameraBodyClearance.HorizontalOffset(position, bodyBase);
            if (fromBody.Length() < _bodies.ClearanceFrom(bodyRadius) && position.Y < _bodies.TopWithClearance(bodyBase, bodyTop)) {

                return true;

            }

            (float aimYaw, float aimPitch) = CameraAngles.LookAngles(aim - position);
            (float playerYaw, float playerPitch) = CameraAngles.LookAngles(pivot - position);
            (_, float headPitch) = CameraAngles.LookAngles(head - position);
            float yawGap = MathF.Abs(MathF.IEEERemainder(aimYaw - playerYaw, 360.0f)) - halfHorizontal;
            float pitchGap = MathF.Abs(aimPitch - playerPitch) - halfVertical;
            float headGap = aimPitch - headPitch - _baseFieldOfView * 0.5f * _settings.HeadMargin;
            return MathF.Max(MathF.Max(yawGap, pitchGap), headGap) > 0.0f;

        }

        // 後ろへ引けるのは壁の手前まで。壁際で高さだけ増えて見下ろしにならないよう、上へ逃がさず、引く量と高さを壁の手前で止める。
        float maxPull = MathF.Max(_settings.MaxPullBack, 0.0f);
        float wallReach = _settings.Distance + maxPull + MathF.Abs(_settings.Side);
        if (maxPull > 0.0f && _obstruction.TryMeasure(pivot, back, wallReach, out float wallDistance)) {

            maxPull = Math.Min(maxPull, Math.Max(wallDistance - _obstruction.CollisionOffset - _settings.Distance, 0.0f));

        }

        float pullBack = SearchMinimum(maxPull, pull => Bad(pull, 0.0f));
        Vector3 cameraPosition = PositionAt(pullBack, 0.0f);
        (float yaw, float pitch) = CameraAngles.LookAngles(aim - cameraPosition);
        (float clampedYaw, float clampedPitch) = KeepPlayerInFrame(cameraPosition, pivot, yaw, pitch);
        return (cameraPosition, clampedYaw, clampedPitch);

    }
    /// <summary>
    /// 条件を満たす最小の値を二分探索で求める。上限でも満たさなければ上限を返す。
    /// </summary>
    /// <param name = "maximum">探索する上限</param>
    /// <param name = "bad">trueなら条件を満たさない（引きが足りない）値を判定する関数</param>
    /// <returns>条件を満たす最小の値、または上限</returns>
    private static float SearchMinimum(float maximum, Func<float, bool> bad) {

        if (!bad(0.0f)) {

            return 0.0f;

        }

        if (maximum <= 0.0f || bad(maximum)) {

            return maximum;

        }

        float low = 0.0f;
        float high = maximum;
        for (int step = 0; step < SearchStepCount; ++step) {

            float middle = (low + high) * 0.5f;
            if (bad(middle)) {

                low = middle;

            }
            else {

                high = middle;

            }

        }

        return high;

    }
    /// <summary>
    /// Playerから見た敵の反対側の向きを、設定した最大の速さで新しい向きへ回す。
    /// </summary>
    /// <param name = "next">新しい後ろ向きの水平な単位ベクトル</param>
    /// <param name = "deltaSeconds">このFrameで進める実時間の秒数</param>
    /// <returns>回した後の後ろ向き</returns>
    private Vector3 TurnBack(Vector3 next, float deltaSeconds) {

        if (_settings.TurnSpeed <= 0.0f || _lockBack == Vector3.Zero) {

            return next;

        }

        float angle = MathF.Acos(Math.Clamp(Vector3.Dot(_lockBack, next), -1.0f, 1.0f));
        float limit = GameMath.DegreesToRadians(_settings.TurnSpeed) * deltaSeconds;
        if (angle <= limit) {

            return next;

        }

        // 回す向きは外積のY成分の符号で決める。真後ろに反転する時は一方へ固定する。
        float sign = _lockBack.Z * next.X - _lockBack.X * next.Z >= 0.0f ? 1.0f : -1.0f;
        float turn = sign * limit;
        float cos = MathF.Cos(turn);
        float sin = MathF.Sin(turn);
        return Vector3.Normalize(new Vector3(_lockBack.X * cos + _lockBack.Z * sin, 0.0f, -_lockBack.X * sin + _lockBack.Z * cos));

    }
    /// <summary>
    /// 後ろの壁を調べる距離を求める。必要距離はCameraを後ろへ置くための距離、最大距離は後ろへ引ける最大の距離まで。
    /// </summary>
    /// <returns>後ろに空いていてほしい距離、壁を調べる最大距離</returns>
    private (float Required, float Reach) WallDistances() {

        float side = MathF.Abs(_settings.Side);
        float required = _settings.Distance + side + _obstruction.CollisionOffset;
        float reach = _settings.Distance + MathF.Max(_settings.MaxPullBack, 0.0f) + side;
        return (required, reach);

    }
    /// <summary>
    /// Playerを置いてよい範囲の、視線から左右・上下へ許す角度（度）を求める。
    /// </summary>
    /// <returns>水平の半角、垂直の半角</returns>
    private (float Horizontal, float Vertical) FrameHalfAngles() {

        (uint width, uint height) = _clientSize();
        float aspect = height > 0 ? (float)width / height : DefaultAspectRatio;
        float halfVertical = _baseFieldOfView * 0.5f * _settings.FrameMargin;
        float halfHorizontal = GameMath.RadiansToDegrees(GameMath.HorizontalHalfAngle(GameMath.DegreesToRadians(_baseFieldOfView * 0.5f), aspect)) * _settings.FrameMargin;
        return (halfHorizontal, halfVertical);

    }

}

/// <summary>
/// Lock-on構図の調整値。PlayerCameraRigのSerialize項目から作る。
/// </summary>
internal sealed record LockOnSettings {

    /// <summary>
    /// Lock-on中にPlayerの後方へ置く距離を取得する。
    /// </summary>
    internal required float Distance { get; init; }
    /// <summary>
    /// Lock-on中に注視点から上へずらす高さを取得する。
    /// </summary>
    internal required float Height { get; init; }
    /// <summary>
    /// Lock-on中に右へずらす距離を取得する。
    /// </summary>
    internal required float Side { get; init; }
    /// <summary>
    /// 後ろへ引いた距離1mあたりに、Cameraを上へ上げる高さを取得する。
    /// </summary>
    internal required float HeightPerPull { get; init; }
    /// <summary>
    /// Lock-on中に後ろへ引ける最大の距離を取得する。
    /// </summary>
    internal required float MaxPullBack { get; init; }
    /// <summary>
    /// Playerを画角のどこまで外側へ置いてよいかを、画角の半分に対する割合で取得する。
    /// </summary>
    internal required float FrameMargin { get; init; }
    /// <summary>
    /// 敵がPlayerの真上や真横にいる時に、後ろ向きを更新しなくなる水平距離を取得する。
    /// </summary>
    internal required float MinHorizontal { get; init; }
    /// <summary>
    /// 敵の頭を画角のどこまで上側へ置いてよいかを、縦画角の半分に対する割合で取得する。
    /// </summary>
    internal required float HeadMargin { get; init; }
    /// <summary>
    /// 後ろ向きを回してよい最大の速さ（度/秒）を取得する。0なら即座に切り替える。
    /// </summary>
    internal required float TurnSpeed { get; init; }
    /// <summary>
    /// 後ろに壁がある時の、壁沿いの回り込みの調整値を取得する。
    /// </summary>
    internal required LockOnWallSwingSettings WallSwing { get; init; }

}
