using System.Numerics;
using Seisei3DActionGame.Framework;

namespace Seisei3DActionGame.Rendering;

/// <summary>
/// GameObject TransformとProjection設定をCore Cameraへ同期する。
/// </summary>
[SceneComponent("Camera")]
public sealed class Camera : Component {

    /// <summary>
    /// Vertical FOVをdegree単位で保持する。
    /// </summary>
    [SerializeField]
    private float fovY = 50.0f;
    /// <summary>
    /// Near Clip Planeを保持する。
    /// </summary>
    [SerializeField]
    private float near = 0.1f;
    /// <summary>
    /// Far Clip Planeを保持する。
    /// </summary>
    [SerializeField]
    private float far = 100.0f;

    /// <summary>
    /// 同じGameObjectへ付けられた位置補正を、開始時の登録順に保持する。
    /// </summary>
    private readonly List<CameraPositionConstraint> constraints = [];

    /// <summary>
    /// Vertical FOVをdegree単位で取得または設定する。Camera演出で一時的に画角を変える時に使う。
    /// </summary>
    public float FieldOfView { get => fovY; set => fovY = float.IsFinite(value) && value > 1.0f && value < 170.0f ? value : throw new ArgumentOutOfRangeException(nameof(value),
        "画角は1度から170度の範囲で指定してください。"); }

    /// <summary>
    /// 付けられた有効な補正だけを視点へ順番に適用する。部品がなければ希望位置を返す。
    /// </summary>
    /// <param name="origin">補正の基準位置</param>
    /// <param name="position">希望する視点</param>
    /// <param name="deltaSeconds">前回からの経過秒数</param>
    /// <param name="smoothReturn">距離の復帰を平滑化するか</param>
    /// <returns>有効な部品による補正後の視点</returns>
    public Vector3 ResolvePosition(Vector3 origin, Vector3 position, float deltaSeconds, bool smoothReturn = true) {

        for (int index = 0; index < constraints.Count; index++) {

            CameraPositionConstraint constraint = constraints[index];
            if (constraint.CanApply) {

                position = constraint.ResolvePosition(origin, position, deltaSeconds, smoothReturn);

            }

        }
        return position;

    }
    /// <summary>
    /// 有効な位置補正へ距離を問い合わせ、最も近い制限を返す。
    /// </summary>
    /// <param name="origin">調べ始める位置</param>
    /// <param name="direction">調べる向き</param>
    /// <param name="maximum">調べる最大距離</param>
    /// <param name="allowedDistance">許容される距離</param>
    /// <returns>制限が見つかった場合はtrue</returns>
    public bool TryGetAllowedDistance(Vector3 origin, Vector3 direction, float maximum, out float allowedDistance) {

        bool limited = false;
        allowedDistance = maximum;
        for (int index = 0; index < constraints.Count; index++) {

            CameraPositionConstraint constraint = constraints[index];
            if (constraint.CanApply && constraint.TryGetAllowedDistance(origin, direction, maximum, out float distance)) {

                allowedDistance = Math.Min(allowedDistance, distance);
                limited = true;

            }

        }
        return limited;

    }
    /// <summary>
    /// 再戦や撮影の再開へ、位置補正の履歴を持ち越さないようにする。
    /// </summary>
    public void ResetPositionConstraints() {

        for (int index = 0; index < constraints.Count; index++) {

            constraints[index].ResetState();

        }

    }
    /// <summary>
    /// 補正を適用した視点から対象を見る姿勢を設定する。
    /// </summary>
    /// <param name="position">希望する視点</param>
    /// <param name="lookAt">変更しない注視点</param>
    /// <param name="fieldOfView">縦の画角</param>
    /// <param name="deltaSeconds">前回からの経過秒数</param>
    /// <param name="smoothReturn">遮蔽物から離れる復帰を平滑化するか</param>
    /// <returns>実際に設定した視点</returns>
    public Vector3 SetView(Vector3 position, Vector3 lookAt, float fieldOfView, float deltaSeconds, bool smoothReturn = false) {

        Vector3 resolved = ResolvePosition(lookAt, position, deltaSeconds, smoothReturn);
        (float yaw, float pitch) = CameraAngles.LookAngles(lookAt - resolved);
        SetPose(resolved, pitch, yaw, fieldOfView);
        return resolved;

    }
    /// <summary>
    /// 計算済みの位置と角度を設定する。注視点を使う補正はSetViewまたはResolvePositionで先に適用する。
    /// </summary>
    /// <param name="position">設定する位置</param>
    /// <param name="pitch">下向きを正とする傾きの角度</param>
    /// <param name="yaw">水平方向の角度</param>
    /// <param name="fieldOfView">縦の画角</param>
    public void SetPose(Vector3 position, float pitch, float yaw, float fieldOfView) {

        FieldOfView = fieldOfView;
        float[] coordinates = GameObject.Transform.Position;
        coordinates[0] = position.X;
        coordinates[1] = position.Y;
        coordinates[2] = position.Z;
        float[] rotation = GameObject.Transform.Rotation;
        rotation[0] = pitch;
        rotation[1] = yaw;
        rotation[2] = 0;

    }
    /// <summary>
    /// 描画に必要な最新状態をNative側へ同期する。
    /// </summary>
    public override void Render() {

        Vector3 forward = GameMath.DirectionFromEuler(GameObject.Transform.Rotation);
        Vector3 position = GameObject.Transform.GetPosition();
        Core.SetCamera(position: position, forward: forward, up: Vector3.UnitY, fovYDegrees: fovY, nearZ: near, farZ: far);

    }
    /// <summary>
    /// World位置を、このCameraで描いた時のClient領域上のPixel位置へ変換する。左上が原点で、Yは下向き。
    /// RendererのLookAtLH / PerspectiveFovLHと同じ計算をC#側で行う。
    /// </summary>
    /// <param name="world">変換するWorld位置</param>
    /// <param name="screen">Client領域上のPixel位置</param>
    /// <returns>Cameraの前方（Near面より奥）にある場合はtrueを返す。</returns>
    public bool TryWorldToScreen(Vector3 world, out Vector2 screen) {

        screen = Vector2.Zero;
        (uint width, uint height) = Core.GetClientSize();
        if (width == 0 || height == 0) {

            return false;

        }

        // View空間の右・上・前の軸を、LookAtLHと同じく前方向と上方向の外積で作る。
        Vector3 eye = GameObject.Transform.GetPosition();
        Vector3 forward = GameMath.DirectionFromEuler(GameObject.Transform.Rotation);
        GameMath.BasisFromForward(forward, out Vector3 right, out Vector3 up);
        Vector3 relative = world - eye;
        float depth = Vector3.Dot(relative, forward);
        if (depth <= near) {

            return false;

        }

        // 透視投影で-1〜1の正規化座標へ直し、Pixel座標へ広げる。
        float tanHalf = MathF.Tan(GameMath.DegreesToRadians(fovY * 0.5f));
        float aspect = (float)width / height;
        float ndcX = Vector3.Dot(relative, right) / (depth * tanHalf * aspect);
        float ndcY = Vector3.Dot(relative, up) / (depth * tanHalf);
        screen = new Vector2((ndcX + 1.0f) * 0.5f * width, (1.0f - ndcY) * 0.5f * height);
        return true;

    }
    /// <summary>
    /// 画面上の点を通る視線の向きを求める。点は画面中央が原点で、画面の高さを1とし、Xは右、Yは下を正とする。
    /// </summary>
    /// <param name="point">画面上の点</param>
    /// <returns>視点から点へ向かう単位の向き</returns>
    public Vector3 ScreenDirection(Vector2 point) {

        Vector3 forward = GameMath.DirectionFromEuler(GameObject.Transform.Rotation);
        GameMath.BasisFromForward(forward, out Vector3 right, out Vector3 up);
        float height = 2.0f * MathF.Tan(GameMath.DegreesToRadians(fovY * 0.5f));
        return Vector3.Normalize(forward + right * (point.X * height) - up * (point.Y * height));

    }
    /// <summary>
    /// World位置を、ScreenDirectionと同じ画面の高さを1とする座標へ変換する。
    /// </summary>
    /// <param name="world">変換するWorld位置</param>
    /// <param name="point">画面上の点</param>
    /// <param name="aspect">画面の横と縦の比</param>
    /// <returns>カメラの前方にあり、画面の大きさが取れればtrue</returns>
    public bool TryScreenPoint(Vector3 world, out Vector2 point, out float aspect) {

        point = Vector2.Zero;
        (uint width, uint height) = Core.GetClientSize();
        aspect = height > 0 ? (float)width / height : 0.0f;
        if (!TryWorldToScreen(world, out Vector2 screen)) {

            return false;

        }

        point = new Vector2(screen.X / height - aspect * 0.5f, screen.Y / height - 0.5f);
        return true;

    }
    /// <summary>
    /// 指定位置の横方向Pixel移動を、透視投影に対応したWorld距離へ変換する。
    /// </summary>
    /// <param name="position">深度を計るWorld位置</param>
    /// <param name="pixels">画面右方向のPixel距離</param>
    /// <returns>同じ深度平面上のWorld Offset。Camera後方や最小化中は0</returns>
    public Vector3 ScreenHorizontalOffset(Vector3 position, float pixels) {

        if (!float.IsFinite(pixels)) {

            throw new ArgumentOutOfRangeException(nameof(pixels), "指定された値が許容範囲外です。");

        }

        (_, uint height) = Core.GetClientSize();
        Vector3 eye = GameObject.Transform.GetPosition();
        Vector3 forward = GameMath.DirectionFromEuler(GameObject.Transform.Rotation);
        float depth = Vector3.Dot(position - eye, forward);
        if (height == 0 || depth <= near) {

            return Vector3.Zero;

        }

        Vector3 right = Vector3.Normalize(Vector3.Cross(Vector3.UnitY, forward));
        return right * (pixels * 2.0f * depth * MathF.Tan(GameMath.DegreesToRadians(fovY * 0.5f)) / height);

    }

    /// <summary>
    /// 開始した位置補正を追加する。毎FrameのComponent検索は行わない。
    /// </summary>
    /// <param name="constraint">同じGameObjectの補正部品</param>
    internal void RegisterConstraint(CameraPositionConstraint constraint) {

        if (!constraints.Contains(constraint)) {

            constraints.Add(constraint);

        }

    }
    /// <summary>
    /// 削除される補正部品だけを一覧から外す。
    /// </summary>
    /// <param name="constraint">削除する補正部品</param>
    internal void UnregisterConstraint(CameraPositionConstraint constraint) => constraints.Remove(constraint);

}
