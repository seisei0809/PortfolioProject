namespace Seisei3DActionGame.Audio;

/// <summary>
/// 音量を独立して設定できる再生グループ。
/// </summary>
public enum AudioBus {

    Music,
    Effects

}

/// <summary>
/// 全体音量と再生グループの音量を合成し、既存Sourceへ変更を通知する。
/// </summary>
public sealed class AudioMixer {

    /// <summary>
    /// 全Sourceへ掛ける音量を保持する。
    /// </summary>
    private float master = 1.0f;
    /// <summary>
    /// グループごとの音量を保持する。
    /// </summary>
    private readonly Dictionary<AudioBus, float> volumes = new() { [AudioBus.Music] = 0.5f, [AudioBus.Effects] = 0.5f };

    /// <summary>
    /// 再生中のSourceへ音量変更を通知する。
    /// </summary>
    public event Action? Changed;
    /// <summary>
    /// 全体音量を取得する。
    /// </summary>
    public float MasterVolume => master;
    /// <summary>
    /// 全体音量を設定し、Sourceへ通知する。
    /// </summary>
    /// <param name="value">0から1の音量</param>
    public void SetMasterVolume(float value) {

        Validate(value);
        master = value;
        Changed?.Invoke();

    }
    /// <summary>
    /// グループの音量を設定し、Sourceへ通知する。
    /// </summary>
    /// <param name="bus">変更する再生グループ</param>
    /// <param name="value">0から1の音量</param>
    public void SetVolume(AudioBus bus, float value) {

        Validate(value);
        if (!volumes.ContainsKey(bus)) {

            throw new ArgumentOutOfRangeException(nameof(bus), "指定された値が許容範囲外です。");

        }
        volumes[bus] = value;
        Changed?.Invoke();

    }
    /// <summary>
    /// 全体・グループ・Sourceの音量を合成する。
    /// </summary>
    /// <param name="bus">Sourceの再生グループ</param>
    /// <param name="sourceGain">Source固有の音量</param>
    /// <returns>Nativeへ渡す最終音量</returns>
    public float ResolveGain(AudioBus bus, float sourceGain) => master * volumes[bus] * sourceGain;
    /// <summary>
    /// 保存値とUIから受け取る音量を検証する。
    /// </summary>
    /// <param name="value">検証する音量</param>
    private static void Validate(float value) {

        if (!float.IsFinite(value) || value < 0.0f || value > 1.0f) {

            throw new ArgumentOutOfRangeException(nameof(value), "指定された値が許容範囲外です。");

        }

    }

}
