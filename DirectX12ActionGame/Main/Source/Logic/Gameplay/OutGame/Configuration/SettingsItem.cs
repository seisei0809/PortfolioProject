namespace Seisei3DActionGame.Application;

/// <summary>
/// 一つの設定項目の見出し・表示値・変更処理をまとめる。
/// </summary>
/// <param name="Id">Sceneの表示欄と対応する識別子</param>
/// <param name="Read">編集値から表示文字列を作る処理</param>
/// <param name="Change">編集値を一段変更する処理</param>
internal sealed record SettingsItem(string Id, Func<UserSettings, string> Read, Func<UserSettings, int, UserSettings> Change) {

    /// <summary>
    /// 左右入力でも増減できる項目かを取得する。
    /// </summary>
    internal bool AllowsHorizontalAdjustment { get; init; }

}

/// <summary>
/// 設定項目の操作と表示を組み立て、画面の行番号から切り離す。
/// </summary>
internal static class UserSettingsItems {

    /// <summary>
    /// 選択できるWindowedの解像度を保持する。
    /// </summary>
    private static readonly (uint Width, uint Height)[] Resolutions = [(960, 540), (1280, 720), (1600, 900), (1920, 1080)];

    /// <summary>
    /// 使用する設定項目を表示順に作る。
    /// </summary>
    /// <param name="audioDevices">現在の出力機器一覧を返す処理</param>
    /// <returns>各項目の独立した定義</returns>
    internal static IReadOnlyList<SettingsItem> Create(Func<IReadOnlyList<string>> audioDevices) => [
        new("resolution", value => $"{value.Width} × {value.Height}", ChangeResolution),
        new("fullscreen", value => OnOff(value.Fullscreen), (value, direction) => value with { Fullscreen = !value.Fullscreen }),
        new("vsync", value => OnOff(value.VSync), (value, direction) => value with { VSync = !value.VSync }),
        new("fps", value => OnOff(value.ShowFps), (value, direction) => value with { ShowFps = !value.ShowFps }),
        new("output", value => OutputName(value.AudioOutputDevice, audioDevices()), (value,
            direction) => value with { AudioOutputDevice = NextOutput(value.AudioOutputDevice, audioDevices(), direction) }),
        new("music", value => $"{value.Music * 100:0}%", (value, direction) => value with { Music = Volume(value.Music,
            direction) }) { AllowsHorizontalAdjustment = true },
        new("effects", value => $"{value.Effects * 100:0}%", (value,
            direction) => value with { Effects = Volume(value.Effects, direction) }) { AllowsHorizontalAdjustment = true }
    ];
    /// <summary>
    /// 有効・無効を短い表示へ変換する。
    /// </summary>
    /// <param name="value">有効状態</param>
    /// <returns>ONまたはOFF</returns>
    private static string OnOff(bool value) => value ? "ON" : "OFF";
    /// <summary>
    /// 音量を一段変更して有効範囲へ丸める。
    /// </summary>
    /// <param name="value">現在の音量</param>
    /// <param name="direction">変更方向</param>
    /// <returns>変更後の音量</returns>
    private static float Volume(float value, int direction) => Math.Clamp(MathF.Round((value + direction * 0.1f) * 10) / 10, 0, 1);
    /// <summary>
    /// 次の解像度を選ぶ。保存値が一覧外なら変更方向の端から選ぶ。
    /// </summary>
    /// <param name="value">編集値</param>
    /// <param name="direction">変更方向</param>
    /// <returns>解像度を変更した編集値</returns>
    private static UserSettings ChangeResolution(UserSettings value, int direction) {

        int index = Array.FindIndex(Resolutions, item => item.Width == value.Width && item.Height == value.Height);
        if (index < 0) {

            index = direction > 0 ? -1 : 0;

        }
        var next = Resolutions[(index + direction + Resolutions.Length) % Resolutions.Length];
        return value with { Width = next.Width, Height = next.Height };

    }
    /// <summary>
    /// 未接続の選択も残して、出力先を一段変更する。
    /// </summary>
    /// <param name="current">現在の選択</param>
    /// <param name="devices">接続中の出力先</param>
    /// <param name="direction">変更方向</param>
    /// <returns>変更後の出力先</returns>
    private static string NextOutput(string current, IReadOnlyList<string> devices, int direction) {

        List<string> choices = [string.Empty, .. devices];
        if (!choices.Contains(current, StringComparer.Ordinal)) {

            choices.Add(current);

        }
        return choices[(choices.IndexOf(current) + direction + choices.Count) % choices.Count];

    }
    /// <summary>
    /// 保存された機器名を接続状態と一緒に表示する。
    /// </summary>
    /// <param name="name">出力先の識別名</param>
    /// <param name="devices">接続中の出力先</param>
    /// <returns>表示する機器名</returns>
    private static string OutputName(string name, IReadOnlyList<string> devices) {

        string display = name.StartsWith("OpenAL Soft on ", StringComparison.Ordinal) ? name[15..] : name;
        return name.Length == 0 ? "システム既定" : display + (devices.Contains(name, StringComparer.Ordinal) ? string.Empty : " (未接続)");

    }

}
