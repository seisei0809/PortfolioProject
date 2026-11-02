using Seisei3DActionGame.Framework;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// カメラの振動を Gamepad の振動へ変える設定。
/// </summary>
/// <param name = "Enabled">振動させる場合はtrue</param>
/// <param name = "MinimumAmplitude">この揺れの振幅（m）未満は振動させず、ここから強さを立ち上げる値</param>
/// <param name = "FullAmplitude">この揺れの振幅（m）で振動の強さが最大（1）になる値</param>
/// <param name = "HighRatio">高周波モーターの強さを低周波モーターの強さに掛ける割合</param>
internal readonly record struct CameraRumbleSettings(bool Enabled, float MinimumAmplitude, float FullAmplitude, float HighRatio);

/// <summary>
/// カメラの揺れの振幅を Gamepad の振動の強さへ変換して送る。
/// </summary>
internal sealed class CameraRumble {

    /// <summary>
    /// 1回の振動の持続時間（秒）を保持する。送り直しが途切れない長さにする。
    /// </summary>
    private const float RumbleDurationSeconds = 0.1f;
    /// <summary>
    /// 強さが変わらなくても振動を送り直す間隔（秒）を保持する。持続時間より短くする。
    /// </summary>
    private const float RefreshIntervalSeconds = 0.05f;
    /// <summary>
    /// 強さがこの値以上強くなった時は、送り直しの間隔を待たずに送るしきい値を保持する。弱まる変化は送り直しの間隔に合わせて送る。
    /// </summary>
    private const float ChangeThreshold = 0.02f;
    /// <summary>
    /// 振動を送る先の入力を保持する。
    /// </summary>
    private readonly Input _input;
    /// <summary>
    /// 振動の有効状態と強さの換算を保持する。
    /// </summary>
    private readonly CameraRumbleSettings _settings;
    /// <summary>
    /// 直前に送った低周波モーターの強さを保持する。
    /// </summary>
    private float _lastLow;
    /// <summary>
    /// 直前に送った高周波モーターの強さを保持する。
    /// </summary>
    private float _lastHigh;
    /// <summary>
    /// 直前に送ってからの経過秒数を保持する。
    /// </summary>
    private float _secondsSinceSend;
    /// <summary>
    /// 振動を送っている最中かを保持する。強さ0を送ると false に戻る。
    /// </summary>
    private bool _sending;
    /// <summary>
    /// 振動を送るかを保持する。falseの間は揺れがあっても送らない。
    /// </summary>
    private bool _enabled;

    /// <summary>
    /// 振動の送り先と設定を受け取って部品を作る。
    /// </summary>
    /// <param name="input">振動を送る入力</param>
    /// <param name="settings">振動の有効状態と強さの換算</param>
    internal CameraRumble(Input input, CameraRumbleSettings settings) {

        ArgumentValidation.NotNull(input);
        _input = input;
        _settings = settings;
        _enabled = settings.Enabled;

    }

    /// <summary>
    /// 振動を送るかを取得または設定する。falseへ変えた時は、送っている振動をすぐ止める。
    /// </summary>
    internal bool Enabled {

        get => _enabled;
        set {

            _enabled = value;
            if (!value) {

                Stop();

            }

        }

    }
    /// <summary>
    /// 揺れの振幅を最小振幅との差から 0 から 1 の強さへ変え、強さが変わった時か送り直す間隔を過ぎた時だけ送る。
    /// </summary>
    /// <param name="amplitude">このFrameの揺れの振幅（m）</param>
    /// <param name="deltaSeconds">このFrameで進める実時間の秒数</param>
    /// <param name="minimumStrength">演出が直接指定する振動の強さ。Timelineの衝撃による強さと大きい方を送る</param>
    internal void Apply(float amplitude, float deltaSeconds, float minimumStrength = 0.0f) {

        // 最小振幅未満の揺れは振動させず、最小から最大までを 0 から 1 の強さへ換算する。高周波は割合を掛けて低周波と別の強さにする。
        float strength = 0.0f;
        if (amplitude >= _settings.MinimumAmplitude) {

            strength = Math.Clamp((amplitude - _settings.MinimumAmplitude) / (_settings.FullAmplitude - _settings.MinimumAmplitude),
                0.0f, 1.0f);

        }
        ApplyStrength(Math.Max(strength, minimumStrength), deltaSeconds);

    }
    /// <summary>
    /// 演出が指定した強さを送る。Cameraの振幅によるしきい値は使わず、有効設定・送り直し・停止は共通にする。
    /// </summary>
    /// <param name="strength">振動の強さ（0から1）</param>
    /// <param name="deltaSeconds">このFrameで進める実時間の秒数</param>
    internal void ApplyStrength(float strength, float deltaSeconds) {

        if (!_enabled || strength <= 0.0f) {

            Stop();
            return;

        }

        _secondsSinceSend += deltaSeconds;
        float high = strength * _settings.HighRatio;
        // 新しい揺れで強くなった時だけすぐ送る。弱まる途中まで毎回送ると、連続した攻撃で送信が詰まり、Gamepadが停止の要求を取りこぼすことがある。
        bool changed = strength - _lastLow >= ChangeThreshold || high - _lastHigh >= ChangeThreshold;
        if (_sending && !changed && _secondsSinceSend < RefreshIntervalSeconds) {

            return;

        }

        Send(strength, high);

    }

    /// <summary>
    /// 送っている振動を止める。送っていない時は何もしない。
    /// </summary>
    internal void Stop() {

        if (!_sending) {

            return;

        }

        // 強さ0を送って止め、次に送る時の比較値も0へ戻す。
        _input.SetGamepadRumble(0.0f, 0.0f, RumbleDurationSeconds);
        _sending = false;
        _lastLow = 0.0f;
        _lastHigh = 0.0f;
        _secondsSinceSend = 0.0f;

    }

    /// <summary>
    /// 指定の強さで振動を送り、次の送り直しまでの経過と比較値を記録する。
    /// </summary>
    /// <param name="low">低周波モーターの強さ（0から1）</param>
    /// <param name="high">高周波モーターの強さ（0から1）</param>
    private void Send(float low, float high) {

        _input.SetGamepadRumble(low, high, RumbleDurationSeconds);
        _lastLow = low;
        _lastHigh = high;
        _secondsSinceSend = 0.0f;
        _sending = true;

    }

}
