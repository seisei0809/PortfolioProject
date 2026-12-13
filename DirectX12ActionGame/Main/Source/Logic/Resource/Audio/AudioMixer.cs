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
    /// 復帰中だけ全音量で鳴らす単発音の目印を保持する。
    /// </summary>
    internal static readonly object RecoveryAccent = new();

    /// <summary>
    /// 全Sourceへ掛ける音量を保持する。
    /// </summary>
    private float master = 1.0f;
    /// <summary>
    /// グループごとの音量を保持する。
    /// </summary>
    private readonly Dictionary<AudioBus, float> volumes = new() { [AudioBus.Music] = 0.5f, [AudioBus.Effects] = 0.5f };
    /// <summary>
    /// 演出の早送り中など、効果音を一時的に止めているかを保持する。
    /// </summary>
    private bool effectsSuspended;
    /// <summary>
    /// ほかの音を抑える演出の所有元を保持する。
    /// </summary>
    private object? focusOwner;
    /// <summary>
    /// 音量を抑えたままにする残り秒数を保持する。
    /// </summary>
    private float focusHold;
    /// <summary>
    /// 音量を戻すのに掛ける秒数を保持する。
    /// </summary>
    private float focusFade;
    /// <summary>
    /// 音量を戻すまでの残り秒数を保持する。
    /// </summary>
    private float focusRemaining;
    /// <summary>
    /// 音量を抑えている間にほかの音へ掛ける倍率を保持する。
    /// </summary>
    private float focusBackgroundGain;
    /// <summary>
    /// 専用の音以外に掛ける演出用の音量を保持する。
    /// </summary>
    private float focusGain = 1.0f;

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
    public float ResolveGain(AudioBus bus, float sourceGain) => ResolveGain(bus, sourceGain, null);

    /// <summary>
    /// 設定音量に消音演出の倍率を掛け、専用の音源は元の音量で鳴らす。
    /// </summary>
    /// <param name="bus">音量グループ</param>
    /// <param name="sourceGain">音源の音量</param>
    /// <param name="foreground">消音対象から外す再生の所有元</param>
    /// <returns>最終音量</returns>
    internal float ResolveGain(AudioBus bus, float sourceGain, object? foreground) =>
        bus == AudioBus.Effects && effectsSuspended ? 0.0f : master * volumes[bus] * sourceGain *
        (foreground is not null && (ReferenceEquals(foreground, focusOwner) ||
            ReferenceEquals(foreground, RecoveryAccent) && focusHold <= 0.0f) ? 1.0f : focusGain);
    /// <summary>
    /// 専用の音以外を即時に絞り、指定秒数の後で元の設定音量へ戻す。
    /// </summary>
    /// <param name="owner">音量補正を所有する演出</param>
    /// <param name="holdSeconds">音量を抑えたままにする秒数</param>
    /// <param name="fadeSeconds">復帰に掛ける秒数</param>
    /// <param name="backgroundGain">ほかの音に掛ける倍率</param>
    internal void BeginFocus(object owner, float holdSeconds, float fadeSeconds, float backgroundGain) {

        focusOwner = owner;
        focusHold = holdSeconds;
        focusRemaining = focusFade = fadeSeconds;
        focusBackgroundGain = focusGain = backgroundGain;
        Changed?.Invoke();

    }
    /// <summary>
    /// 消音を終えたら効果音とBGMを線形に戻す。
    /// </summary>
    /// <param name="deltaSeconds">演出と同じ実時間の経過秒数</param>
    internal void TickFocus(float deltaSeconds) {

        if (focusOwner is null || deltaSeconds <= 0.0f) {

            return;

        }

        if (deltaSeconds <= focusHold) {

            focusHold -= deltaSeconds;
            return;

        }
        focusRemaining = Math.Max(0.0f, focusRemaining - (deltaSeconds - focusHold));
        focusHold = 0.0f;
        if (focusRemaining == 0.0f) {

            EndFocus(focusOwner);
            return;

        }
        focusGain = float.Lerp(focusBackgroundGain, 1.0f, 1.0f - focusRemaining / focusFade);
        Changed?.Invoke();

    }
    /// <summary>
    /// 演出の破棄時に消音を解除する。別の演出が始まっていればその状態を保つ。
    /// </summary>
    /// <param name="owner">解除する演出</param>
    internal void EndFocus(object owner) {

        if (!ReferenceEquals(owner, focusOwner)) {

            return;

        }
        ResetFocus();

    }
    /// <summary>
    /// コンテンツの切り替えで、前の演出が使っていた一時的な音量補正を解除する。
    /// </summary>
    internal void ResetFocus() {

        if (focusOwner is null) {

            return;

        }

        focusOwner = null;
        focusHold = 0.0f;
        focusGain = 1.0f;
        Changed?.Invoke();

    }
    /// <summary>
    /// 効果音を一時的に止めるか戻す。設定の音量は変えない。
    /// </summary>
    /// <param name="suspended">止めるならtrue</param>
    public void SuspendEffects(bool suspended) {

        if (effectsSuspended == suspended) {

            return;

        }
        effectsSuspended = suspended;
        Changed?.Invoke();

    }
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
