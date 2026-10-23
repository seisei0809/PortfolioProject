using Seisei3DActionGame.Assets;
using Seisei3DActionGame.Data;
using Seisei3DActionGame.Rendering;
using static Seisei3DActionGame.SettingsValidation;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// Playerの通常移動の調整値。
/// </summary>
public sealed class PlayerMovementSettings : IValidatable {

    /// <summary>
    /// 歩きで入力を最大にした時の移動速度（m/s）を取得または設定する。
    /// </summary>
    public float WalkSpeed { get; set; } = 3.5f;
    /// <summary>
    /// 1秒あたりの最大旋回角度を取得または設定する。
    /// </summary>
    public float RotationSpeed { get; set; } = 360.0f;
    /// <summary>
    /// WalkSpeedで移動した時のWalk Animation再生倍率を取得または設定する。
    /// </summary>
    public float WalkAnimationSpeed { get; set; } = 1.0f;
    /// <summary>
    /// 走る時の移動速度（m/s）を取得または設定する。
    /// </summary>
    public float RunSpeed { get; set; } = 6.5f;
    /// <summary>
    /// 走りを許可された時に切り替わる入力の倒し量（0〜1）を取得または設定する。Keyboardは回避後の保持中だけ走れる。
    /// </summary>
    public float RunThreshold { get; set; } = 0.9f;
    /// <summary>
    /// Run Animationの再生倍率を取得または設定する。
    /// </summary>
    public float RunAnimationSpeed { get; set; } = 1.0f;
    /// <summary>
    /// この倒し量（0〜1）以下は止まっているものとして扱う。
    /// </summary>
    public float IdleThreshold { get; set; } = 0.05f;
    /// <summary>
    /// 歩きの再生倍率を倒し量に比例させる時の、倍率の下限（0〜1）を取得または設定する。
    /// </summary>
    public float WalkAnimationMinimum { get; set; } = 0.3f;
    /// <summary>
    /// この設定の必須値と範囲を検証する。
    /// </summary>
    /// <param name = "path">設定のPath</param>
    public void Validate(string path) {

        Number(value: WalkSpeed, path: path + ".walkSpeed", inclusiveMinimum: false);
        Number(value: RunSpeed, path: path + ".runSpeed", inclusiveMinimum: false);
        Number(value: RotationSpeed, path: path + ".rotationSpeed", inclusiveMinimum: false);
        Number(value: WalkAnimationSpeed, path: path + ".walkAnimationSpeed", inclusiveMinimum: false);
        Number(value: RunAnimationSpeed, path: path + ".runAnimationSpeed", inclusiveMinimum: false);
        Number(value: RunThreshold, path: path + ".runThreshold", maximum: 1, inclusiveMinimum: false);
        Number(value: IdleThreshold, path: path + ".idleThreshold", maximum: 1, inclusiveMaximum: false);
        Number(value: WalkAnimationMinimum, path: path + ".walkAnimationMinimum", maximum: 1, inclusiveMinimum: false);

    }

}
