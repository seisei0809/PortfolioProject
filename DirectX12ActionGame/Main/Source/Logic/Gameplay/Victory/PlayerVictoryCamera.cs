using System.Numerics;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 人物の向きを変えずに正面へ回り込み、ピースで上半身へ寄る。
/// </summary>
internal sealed class PlayerVictoryCamera : ICameraDirector {

    /// <summary>
    /// 撮影する人物を保持する。
    /// </summary>
    private readonly PlayerController player;
    /// <summary>
    /// 画面比を取得するRigを保持する。
    /// </summary>
    private readonly PlayerCameraRig? rig;
    /// <summary>
    /// 描画中の上半身の横位置を読むボーン名を保持する。
    /// </summary>
    private readonly string focusBone;
    /// <summary>
    /// 現在の撮影設定を保持する。
    /// </summary>
    private CinematicShotSettings shot;
    /// <summary>
    /// 合流開始時と現在の構図を保持する。
    /// </summary>
    private (CameraView From, CameraView Current) views;
    /// <summary>
    /// 構図を切り替えた後の実秒数を保持する。
    /// </summary>
    private float elapsed;
    /// <summary>
    /// 決めのカットを次の評価で即時反映するかを保持する。
    /// </summary>
    private bool cut;
    /// <summary>
    /// 短い揺れの残り時間・全体時間・振幅を保持する。
    /// </summary>
    private (float Remaining, float Seconds, float Amplitude) punch;

    /// <summary>
    /// 正面への回り込みが完了したかを取得する。
    /// </summary>
    internal bool IsMoveComplete => elapsed >= MathF.Max(shot.BlendSeconds, shot.TravelSeconds);
    /// <summary>
    /// 勝利カメラの揺れをコントローラー振動へ変換しない。
    /// </summary>
    public float? RumbleStrength => 0.0f;
    /// <summary>
    /// 他のTimelineの衝撃を勝利演出へ持ち込まない。
    /// </summary>
    public bool RumbleFromTimeline => false;
    /// <summary>
    /// 現在の視点を新しい演出の始点として取得する。
    /// </summary>
    /// <param name="player">撮影する人物</param>
    /// <param name="rig">現在のカメラ</param>
    /// <param name="shot">最初の構図</param>
    /// <param name="focusBone">横位置の基準にする胴体のボーン名</param>
    internal PlayerVictoryCamera(PlayerController player, PlayerCameraRig? rig, CinematicShotSettings shot, string focusBone) {

        this.player = player;
        this.rig = rig;
        this.shot = shot;
        this.focusBone = focusBone;
        CameraView initial = rig?.CurrentView ?? Desired();
        views = (initial, initial);

    }
    /// <summary>
    /// 合流元を保持して次の構図への移動を始める。
    /// </summary>
    /// <param name="next">移動先の構図</param>
    internal void MoveTo(CinematicShotSettings next) {

        shot = next;
        views.From = views.Current;
        if (next.OrbitBlend) {

            views.From = views.From with { LookAt = FocusPoint() };

        }
        elapsed = 0;
        cut = false;

    }
    /// <summary>
    /// 次の描画で決めの構図へ切り替える。
    /// </summary>
    /// <param name="next">切替先の構図</param>
    internal void CutTo(CinematicShotSettings next) {

        MoveTo(next);
        cut = true;

    }
    /// <summary>
    /// 決めの瞬間の短い揺れを開始する。
    /// </summary>
    /// <param name="seconds">揺れの長さ</param>
    /// <param name="amplitude">横方向の振幅</param>
    internal void Punch(float seconds, float amplitude) => punch = (seconds, seconds, amplitude);
    /// <summary>
    /// 相対構図を評価し、人物を横切らず正面へ合流する。
    /// </summary>
    /// <param name="deltaSeconds">実時間の経過秒数</param>
    /// <returns>このFrameの視点</returns>
    public CameraView Evaluate(float deltaSeconds) {

        elapsed += deltaSeconds;
        CameraView desired = Desired();
        if (cut) {

            views.From = views.Current = desired;
            cut = false;

        }
        float t = Math.Clamp(elapsed / shot.BlendSeconds, 0, 1);
        float blend = shot.Ease == "out" ? EaseCurves.EaseOutCubic(t) : GameMath.SmoothStep(t);
        CameraView next = new(Vector3.Lerp(views.From.Position, desired.Position, blend),
            Vector3.Lerp(views.From.LookAt, desired.LookAt, blend), float.Lerp(views.From.FieldOfView, desired.FieldOfView, blend));
        if (shot.OrbitBlend && t < 1) {

            next = next with { Position = OrbitPosition(views.From, desired, blend) };

        }
        // 壁の判定はPlayerCameraRigで行う。被写体の注視点を移動用の判定で押し出さない。
        views.Current = next;
        punch.Remaining = MathF.Max(0, punch.Remaining - deltaSeconds);
        if (punch.Remaining > 0) {

            Vector3 side = GameMath.RightOf(player.Forward);
            float offset = MathF.Sin(punch.Remaining * MathF.Tau / punch.Seconds) * punch.Remaining / punch.Seconds * punch.Amplitude;
            next = next with { Position = next.Position + side * offset };

        }
        return next;

    }
    /// <summary>
    /// 人物の正面を基準に距離・画角・画面内位置を求める。
    /// </summary>
    /// <returns>移動先の構図</returns>
    private CameraView Desired() {

        float t = Math.Clamp(elapsed / shot.TravelSeconds, 0, 1);
        if (shot.OrbitBlend) {

            t = GameMath.SmoothStep(t);

        }
        CameraShotPoint start = shot.Start;
        CameraShotPoint end = shot.End;
        Vector3 axis = GameMath.Flat(player.Forward);
        axis = axis.LengthSquared() > float.Epsilon ? Vector3.Normalize(axis) : Vector3.UnitZ;
        float radius = float.Lerp(new Vector2(start.Distance, start.Side).Length(), new Vector2(end.Distance, end.Side).Length(), t);
        float angle = float.Lerp(MathF.Atan2(start.Side, start.Distance), MathF.Atan2(end.Side, end.Distance),
            t) + GameMath.DegreesToRadians(shot.YawDegrees);
        Vector3 look = FocusPoint() + Vector3.UnitY * shot.LookHeight;
        Vector3 position = look + (axis * MathF.Cos(angle) + GameMath.RightOf(axis) * MathF.Sin(angle)) * radius + Vector3.UnitY * float.Lerp(start.Height,
            end.Height, t);
        float fov = float.Lerp(start.FieldOfView, end.FieldOfView, t);
        Vector3 forward = Vector3.Normalize(look - position);
        GameMath.BasisFromForward(forward, out Vector3 right, out Vector3 up);
        float halfHeight = Vector3.Distance(position, look) * MathF.Tan(GameMath.DegreesToRadians(fov * 0.5f));
        Vector3 framing = right * ((0.5f - shot.FrameX) * 2 * halfHeight * (rig?.ViewAspect ?? 16.0f / 9)) + up * ((shot.FrameY - 0.5f) * 2 * halfHeight);
        return new(position + framing, look + framing, fov);

    }
    /// <summary>
    /// 描画中の胴体へ水平の中心を合わせ、高さは従来の構図の基準を保つ。
    /// </summary>
    /// <returns>撮影する上半身の基準点</returns>
    private Vector3 FocusPoint() {

        if (!EffekseerSpawner.TryGetBoneWorldPosition(player, focusBone, out Vector3 body)) {

            throw new InvalidDataException($"勝利カメラの基準ボーンが見つかりません: {focusBone}");

        }
        return new(body.X, player.AimPoint.Y, body.Z);

    }
    /// <summary>
    /// 被写体までの水平距離を保って最短の円弧で回り込む。
    /// </summary>
    /// <param name="from">移動前の構図</param>
    /// <param name="to">移動先の構図</param>
    /// <param name="blend">合流率</param>
    /// <returns>円弧上の撮影位置</returns>
    private static Vector3 OrbitPosition(CameraView from, CameraView to, float blend) {

        Vector3 start = from.Position - from.LookAt;
        Vector3 end = to.Position - to.LookAt;
        float startAngle = MathF.Atan2(start.X, start.Z);
        float delta = MathF.Atan2(end.X, end.Z) - startAngle;
        float turn = MathF.Atan2(MathF.Sin(delta), MathF.Cos(delta));
        float angle = startAngle + turn * blend;
        float radius = float.Lerp(new Vector2(start.X, start.Z).Length(), new Vector2(end.X, end.Z).Length(), blend);
        return Vector3.Lerp(from.LookAt, to.LookAt, blend) + new Vector3(MathF.Sin(angle) * radius, float.Lerp(start.Y,
            end.Y, blend), MathF.Cos(angle) * radius);

    }
}
