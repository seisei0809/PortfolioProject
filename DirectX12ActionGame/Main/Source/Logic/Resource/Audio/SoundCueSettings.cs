using System.Numerics;
using Seisei3DActionGame.Native;

namespace Seisei3DActionGame.Audio;

/// <summary>
/// 音の識別子に対応する素材と再生方法を保持する。
/// </summary>
public sealed class SoundCueSettings {

    /// <summary>
    /// Pack内の音声素材を取得または設定する。
    /// </summary>
    public string Path { get; set; } = string.Empty;
    /// <summary>
    /// 同時に重ねられる再生数を取得または設定する。
    /// </summary>
    public int Voices { get; set; } = 4;
    /// <summary>
    /// 持続再生するかを取得または設定する。
    /// </summary>
    public bool Loop { get; set; }
    /// <summary>
    /// Musicの音量を使うかを取得または設定する。
    /// </summary>
    public bool Music { get; set; }
    /// <summary>
    /// 素材固有の音量倍率を取得または設定する。1が基準。
    /// </summary>
    public float Gain { get; set; } = 1.0f;
    /// <summary>
    /// ほぼ同時の単発音をまとめる最短の実時間間隔を秒で保持する。
    /// </summary>
    public float MinimumInterval { get; set; }
    /// <summary>
    /// 発生位置から距離減衰と左右定位を行うかを取得または設定する。
    /// </summary>
    public bool Spatial { get; set; }
    /// <summary>
    /// 減衰を始める距離をメートルで取得または設定する。
    /// </summary>
    public float ReferenceDistance { get; set; } = 30.0f;
    /// <summary>
    /// 距離減衰の計算を止める最大距離を取得または設定する。
    /// </summary>
    public float MaximumDistance { get; set; } = 100.0f;
    /// <summary>
    /// 距離による減衰の強さを取得または設定する。
    /// </summary>
    public float RolloffFactor { get; set; } = 0.5f;

    /// <summary>
    /// 素材の存在と再生設定を検証する。
    /// </summary>
    /// <param name="exists">Pack内の存在確認</param>
    internal void Validate(Func<string, bool> exists) {

        if (string.IsNullOrWhiteSpace(Path) || !exists(Path) || Voices < 1 || Voices > 64 || !float.IsFinite(MinimumInterval) || MinimumInterval < 0 || !float.IsFinite(Gain) || Gain < 0 || Music && (!Loop || Voices != 1 || Spatial) || !float.IsFinite(ReferenceDistance) || ReferenceDistance <= 0 || !float.IsFinite(MaximumDistance) || MaximumDistance < ReferenceDistance || !float.IsFinite(RolloffFactor) || RolloffFactor < 0) {

            throw new InvalidDataException($"音の識別子が不正です: {Path}");

        }

    }
    /// <summary>
    /// 保存済みの共通音量と素材の設定からNativeへ渡す値を作る。
    /// </summary>
    /// <param name="mixer">共通音量</param>
    /// <param name="position">発音地点。2Dの音では定位に使わない</param>
    /// <param name="gain">今回の再生だけに掛ける音量</param>
    /// <param name="foreground">消音から外す再生の所有元</param>
    /// <returns>再生設定</returns>
    internal unsafe CoreAudioSourceData Data(AudioMixer mixer, Vector3 position = default, float gain = 1.0f, object? foreground = null) {

        CoreAudioSourceData data = new() {

            gain = mixer.ResolveGain(Music ? AudioBus.Music : AudioBus.Effects, Gain * gain, foreground),
            pitch = 1.0f,
            referenceDistance = ReferenceDistance,
            maximumDistance = MaximumDistance,
            rolloffFactor = RolloffFactor,
            spatial = Spatial ? 1 : 0,
            loop = Loop ? 1 : 0,
            playOnStart = 0

        };
        data.position[0] = position.X;
        data.position[1] = position.Y;
        data.position[2] = position.Z;
        return data;

    }

}
