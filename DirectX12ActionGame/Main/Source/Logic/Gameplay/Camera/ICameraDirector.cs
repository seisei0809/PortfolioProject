using System.Numerics;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// PlayerCameraRigの通常の追従を置き換えて、Cameraの視点を毎Frame決める演出の契約。
/// 登場・せめぎあい・とどめなど、場面ごとのカメラワークはこの契約の実装として足す。
/// </summary>
internal interface ICameraDirector {

    /// <summary>
    /// 演出を進め、このFrameのCameraの視点を返す。
    /// </summary>
    /// <param name="deltaSeconds">このFrameで進める実時間の秒数</param>
    /// <returns>Cameraの位置・注視点・画角</returns>
    CameraView Evaluate(float deltaSeconds);

    /// <summary>
    /// 直前のEvaluateで加えた揺れの振幅（m）を取得する。揺れのない演出は0を返す。
    /// </summary>
    float ShakeAmplitude => 0.0f;
    /// <summary>
    /// 演出自身が指定する振動の強さ（0から1）を取得する。nullは演出のCamera振幅から換算する。Timelineの衝撃は別途合成する。
    /// </summary>
    float? RumbleStrength => null;
    /// <summary>
    /// 直接指定する振動へTimelineの衝撃も合成するかを取得する。結果の揺れで再振動させたくない演出はfalseを返す。
    /// </summary>
    bool RumbleFromTimeline => true;
    /// <summary>
    /// Cameraに付けた位置補正（壁や柱を避けて前へ押し出す）を演出の視点にも掛けるかを取得する。
    /// 台本で視点を決めて撮る演出は、間の回廊や柱で押し出されると構図が崩れるのでfalseを返す。
    /// </summary>
    bool UsePositionConstraints => true;

}

/// <summary>
/// 演出が決めたCameraの視点。
/// </summary>
/// <param name="Position">Cameraのworld位置</param>
/// <param name="LookAt">注視するworld位置</param>
/// <param name="FieldOfView">縦画角（度）</param>
internal readonly record struct CameraView(Vector3 Position, Vector3 LookAt, float FieldOfView);
