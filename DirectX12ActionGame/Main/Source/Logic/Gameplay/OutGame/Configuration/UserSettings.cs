using Seisei3DActionGame.Audio;
using Seisei3DActionGame.Framework;

namespace Seisei3DActionGame.Application;

/// <summary>
/// 保存する表示・音声・操作機器の設定。
/// </summary>
internal sealed record UserSettings {

    /// <summary>
    /// Windowedの横幅を取得する。
    /// </summary>
    public uint Width { get; init; } = 1280;
    /// <summary>
    /// Windowedの縦幅を取得する。
    /// </summary>
    public uint Height { get; init; } = 720;
    /// <summary>
    /// Fullscreenを使うかを取得する。
    /// </summary>
    public bool Fullscreen { get; init; }
    /// <summary>
    /// 垂直同期を有効にするかを取得する。新規設定の既定はON。
    /// </summary>
    public bool VSync { get; init; } = true;
    /// <summary>
    /// 画面へFPSを表示するかを取得する。既定はOFF。
    /// </summary>
    public bool ShowFps { get; init; }
    /// <summary>
    /// 使用する機器の識別子を取得する。空ならKeyboard/Mouse。
    /// </summary>
    public string InputDevice { get; init; } = string.Empty;
    /// <summary>
    /// 音声出力先の名前を取得する。空ならシステム既定。
    /// </summary>
    public string AudioOutputDevice { get; init; } = string.Empty;
    /// <summary>
    /// BGM音量を取得する。
    /// </summary>
    public float Music { get; init; } = 0.5f;
    /// <summary>
    /// 効果音の音量を取得する。
    /// </summary>
    public float Effects { get; init; } = 0.5f;

    /// <summary>
    /// 読み込んだ設定が安全に適用できるかを調べる。
    /// </summary>
    /// <returns>表示範囲と音量が有効ならtrue</returns>
    internal bool IsValid() => Width >= 640 && Height >= 360 && Width <= 7680 && Height <= 4320 &&
        InputDevice is not null && !InputDevice.Contains('\0') && System.Text.Encoding.UTF8.GetByteCount(InputDevice) < 1024 &&
        AudioOutputDevice is not null && !AudioOutputDevice.Contains('\0') && System.Text.Encoding.UTF8.GetByteCount(AudioOutputDevice) < 4096 &&
        new[] { Music, Effects }.All(value => float.IsFinite(value) && value >= 0.0f && value <= 1.0f);
    /// <summary>
    /// 起動時は全項目を、変更時は直前の値と異なる項目だけをRuntimeへ適用する。
    /// </summary>
    /// <param name="context">表示と音声の接続先</param>
    /// <param name="previous">変更前の設定。nullなら全項目を適用する</param>
    internal void Apply(GameContext context, UserSettings? previous = null) {

        if (!IsValid()) {

            throw new InvalidDataException("ユーザー設定が不正です。");

        }
        // Windowedのサイズと表示Modeは同じ処理で整合させ、音量変更では触らない。
        if (previous is null || Width != previous.Width || Height != previous.Height || Fullscreen != previous.Fullscreen) {

            if (!Fullscreen || !context.Core.IsFullscreen) {

                context.Core.SetFullscreen(false);
                if (context.Core.GetClientSize() != (Width, Height)) {

                    context.Core.SetWindowSize(Width, Height);

                }

            }
            context.Core.SetFullscreen(Fullscreen);

        }
        if (previous is null || VSync != previous.VSync) {

            context.Core.VSync = VSync;

        }
        if (previous is null || InputDevice != previous.InputDevice) {

            context.Input.SelectDevice(InputDevice);

        }
        if (previous is null || AudioOutputDevice != previous.AudioOutputDevice) {

            // 起動時に未接続の機器は既定へ出し、保存済みの機器名自体は保持する。
            string output = AudioOutputDevice.Length == 0 || context.Core.GetAudioOutputDevices().Contains(AudioOutputDevice,
                StringComparer.Ordinal)
                ? AudioOutputDevice : string.Empty;
            context.Core.SetAudioOutputDevice(output);

        }
        if (previous is null) {

            context.Audio.SetMasterVolume(1.0f);

        }
        if (previous is null || Music != previous.Music) {

            context.Audio.SetVolume(AudioBus.Music, Music);

        }
        if (previous is null || Effects != previous.Effects) {

            context.Audio.SetVolume(AudioBus.Effects, Effects);

        }

    }

}

/// <summary>
/// ユーザーのレジストリへ設定を保存し、欠落・破損時は既定値へ戻す。
/// </summary>
internal sealed class SettingsStore {

    /// <summary>
    /// ゲーム名キーの読み書き先を保持する。
    /// </summary>
    private readonly RegistryUserData data;

    /// <summary>
    /// ゲームの保存先へ接続する。
    /// </summary>
    /// <param name="data">ユーザー用レジストリの保存先</param>
    internal SettingsStore(RegistryUserData data) {

        this.data = data;

    }
    /// <summary>
    /// 保存値を読み、欠落・破損・範囲外なら既定値を返す。キーは作らない。
    /// </summary>
    /// <returns>適用可能な設定</returns>
    internal UserSettings Load() {

        try {

            UserSettings? settings = data.Read(RegistryUserData.SettingsValue) is byte[] binary ? SettingsBinaryCodec.Decode(binary) : null;
            if (settings is not null && settings.IsValid()) {

                return settings;

            }

        }
        catch (Exception exception) when (exception is IOException or InvalidDataException or UnauthorizedAccessException or System.Security.SecurityException) {

            Console.Error.WriteLine("設定を初期化しました: " + exception.Message);

        }
        return new UserSettings();

    }
    /// <summary>
    /// 検証済みの設定を一つのレジストリ値へ保存する。
    /// </summary>
    /// <param name="settings">保存する設定</param>
    /// <returns>保存できた場合はtrue</returns>
    internal bool Save(UserSettings settings) {

        if (!settings.IsValid()) {

            data.ReportFailure(UserDataOperation.Save);
            return false;

        }
        try {

            data.Write(RegistryUserData.SettingsValue, SettingsBinaryCodec.Encode(settings));
            return true;

        }
        catch (Exception exception) when (exception is IOException or InvalidDataException or UnauthorizedAccessException or System.Security.SecurityException) {

            data.ReportFailure(UserDataOperation.Save);
            Console.Error.WriteLine("設定の保存に失敗しました: " + exception.Message);
            return false;

        }

    }
    /// <summary>
    /// 設定の保存値だけを削除する。既定値は書き戻さない。
    /// </summary>
    /// <returns>削除できたか</returns>
    internal bool Delete() {

        try {

            data.Delete(RegistryUserData.SettingsValue);
            return true;

        }
        catch (Exception exception) when (exception is IOException or InvalidDataException or UnauthorizedAccessException or System.Security.SecurityException) {

            data.ReportFailure(UserDataOperation.Delete);
            Console.Error.WriteLine("設定の削除に失敗しました: " + exception.Message);
            return false;

        }

    }

}
