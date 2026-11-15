using Seisei3DActionGame.Data;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 連続撮影の始終点と、直前の速度を引き継ぐ遷移時間を保持する。
/// </summary>
public sealed class CinematicShotSettings : IValidatable {

    /// <summary>
    /// 移動開始時の相対構図を取得または設定する。
    /// </summary>
    public CameraShotPoint Start { get; set; } = new();
    /// <summary>
    /// 移動終了時の相対構図を取得または設定する。
    /// </summary>
    public CameraShotPoint End { get; set; } = new();
    /// <summary>
    /// 前の構図から合流する実秒数を取得または設定する。
    /// </summary>
    public float BlendSeconds { get; set; }
    /// <summary>
    /// 始点から終点まで移動する実秒数を取得または設定する。
    /// </summary>
    public float TravelSeconds { get; set; }
    /// <summary>
    /// 構図を変えずに加える平行移動の揺れの最大振幅（m）を取得または設定する。
    /// </summary>
    public float ShakeAmplitude { get; set; }
    /// <summary>
    /// 不規則な揺れの基準周波数（Hz）を取得または設定する。
    /// </summary>
    public float ShakeFrequency { get; set; }
    /// <summary>
    /// 構図の基準軸を水平に回す角度を取得または設定する。
    /// </summary>
    public float YawDegrees { get; set; }
    /// <summary>
    /// 被写体を置く画面内の横位置（左0・右1）を取得または設定する。
    /// </summary>
    public float FrameX { get; set; } = 0.5f;
    /// <summary>
    /// 被写体を置く画面内の縦位置（上0・下1）を取得または設定する。
    /// </summary>
    public float FrameY { get; set; } = 0.5f;
    /// <summary>
    /// 距離と横ずれの基準軸をボス戦の軸ではなくPlayerの正面と右へ取るかを取得または設定する。
    /// </summary>
    public bool PlayerFront { get; set; }
    /// <summary>
    /// 前の構図から合流するときに、被写体までの水平距離を保った円弧で回り込むかを取得または設定する。
    /// </summary>
    public bool OrbitBlend { get; set; }
    /// <summary>
    /// 注視点を人物の基準点から上下へずらす高さ（m）を取得または設定する。
    /// </summary>
    public float LookHeight { get; set; }
    /// <summary>
    /// 合流の進み方を取得または設定する。Smoothは直前の速度を持ち越し、EaseOutは速度を持ち越さずに止まる。
    /// </summary>
    public CinematicEase Ease { get; set; } = CinematicEase.Smooth;
    /// <summary>
    /// 両構図と正の有限時間を検証する。
    /// </summary>
    /// <param name="path">設定元のPath</param>
    public void Validate(string path) {

        SettingsValidation.Part(Start, path + ".start");
        SettingsValidation.Part(End, path + ".end");
        SettingsValidation.Number(BlendSeconds, path + ".blendSeconds", 0, float.PositiveInfinity, inclusiveMinimum: false);
        SettingsValidation.Number(TravelSeconds, path + ".travelSeconds", 0, float.PositiveInfinity, inclusiveMinimum: false);
        SettingsValidation.Number(ShakeAmplitude, path + ".shakeAmplitude", 0);
        SettingsValidation.Number(ShakeFrequency, path + ".shakeFrequency", 0);
        SettingsValidation.Require(ShakeAmplitude == 0 || ShakeFrequency > 0, path + ".shakeFrequency",
            "揺れの周波数には正の値を指定してください。");
        SettingsValidation.Number(YawDegrees, path + ".yawDegrees", -180, 180);
        SettingsValidation.Number(FrameX, path + ".frameX", 0, 1);
        SettingsValidation.Number(FrameY, path + ".frameY", 0, 1);
        SettingsValidation.Number(LookHeight, path + ".lookHeight", float.NegativeInfinity);
        SettingsValidation.Require(Enum.IsDefined(Ease), path + ".ease", "合流の進み方の名前を指定してください。");

    }

}
