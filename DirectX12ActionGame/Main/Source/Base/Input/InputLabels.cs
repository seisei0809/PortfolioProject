using System.Runtime.CompilerServices;

namespace Seisei3DActionGame.Framework;

/// <summary>
/// 実BindingのControl名を、接続機器の刻印に合わせた操作表記へ変換する。
/// </summary>
public static class InputLabels {

    /// <summary>
    /// Actionの寿命に合わせ、機種ごとに生成した表示文字列を保持する。
    /// </summary>
    private static readonly ConditionalWeakTable<InputAction, Dictionary<int, string>> Cache = new();
    /// <summary>
    /// Xboxの物理配置順の刻印を保持する。
    /// </summary>
    private static readonly string[] Xbox = ["A", "B", "X", "Y", "LB", "RB", "LT", "RT", "左スティック押込", "右スティック押込", "Menu", "View"];
    /// <summary>
    /// PlayStationの物理配置順の刻印を保持する。
    /// </summary>
    private static readonly string[] PlayStation = ["×", "○", "□", "△", "L1", "R1", "L2", "R2", "L3", "R3", "OPTIONS", "SHARE"];
    /// <summary>
    /// Nintendoの物理配置順の刻印を保持する。
    /// </summary>
    private static readonly string[] Nintendo = ["B", "A", "Y", "X", "L", "R", "ZL", "ZR", "左スティック押込", "右スティック押込", "+", "−"];
    /// <summary>
    /// 機種を特定できない場合の物理配置名を保持する。
    /// </summary>
    private static readonly string[] Generic = ["下ボタン", "右ボタン", "左ボタン", "上ボタン", "左ショルダー", "右ショルダー", "左トリガー", "右トリガー",
        "左スティック押込", "右スティック押込", "メニュー", "ビュー"];
    /// <summary>
    /// 刻印配列と対応する物理Control名を保持する。
    /// </summary>
    private static readonly string[] PadControls = ["buttonsouth", "buttoneast", "buttonwest", "buttonnorth",
        "leftshoulder", "rightshoulder", "lefttrigger", "righttrigger", "leftstickbutton", "rightstickbutton", "menu", "view"];

    /// <summary>
    /// 選択した機器の接続状態に合わせてActionの操作名を返す。
    /// </summary>
    /// <param name="input">実Bindingと選択機器の取得先</param>
    /// <param name="action">一意なAction名</param>
    /// <returns>実Bindingに対応する操作表記</returns>
    public static string For(Input input, string action) => For(input,
        input.SelectedGamepad is { Connected: true } pad ? pad.Layout : null, action);
    /// <summary>
    /// 使用機器を変更せず、候補機器での操作表記を実Bindingから返す。
    /// </summary>
    /// <param name="input">実Bindingの取得先</param>
    /// <param name="layout">候補の刻印。nullならKeyboard/Mouse</param>
    /// <param name="action">一意なAction名</param>
    /// <returns>候補機器の操作表記</returns>
    public static string For(Input input, GamepadLayout? layout, string action) {

        InputAction definition = input.ActionMaps.SelectMany(map => map.Actions).Single(item => item.Name.Equals(action,
            StringComparison.OrdinalIgnoreCase));
        return For(definition, layout);

    }
    /// <summary>
    /// 指定したActionのBindingを機器別の表記へ変換する。同名Actionが複数ある場合にも使用できる。
    /// </summary>
    /// <param name="action">表示するAction</param>
    /// <param name="layout">刻印。nullならKeyboard/Mouse</param>
    /// <returns>Bindingに対応する操作表記。対象Bindingがなければ未割当</returns>
    public static string For(InputAction action, GamepadLayout? layout) {

        Dictionary<int, string> labels = Cache.GetOrCreateValue(action);
        int key = layout is null ? -1 : (int)layout.Value;
        if (!labels.TryGetValue(key, out string? label)) {

            InputBindingInfo[] bindings = action.Bindings.Where(binding => layout is null ? binding.Device != InputDevice.Gamepad : binding.Device == InputDevice.Gamepad).ToArray();
            label = Format(bindings, layout);
            labels.Add(key, label);

        }
        return label;

    }
    /// <summary>
    /// Composite方向をまとめ、単独Controlと区別して並べる。
    /// </summary>
    /// <param name="bindings">対象機器のBinding</param>
    /// <param name="layout">機種の刻印</param>
    /// <returns>表示する文字列</returns>
    private static string Format(InputBindingInfo[] bindings, GamepadLayout? layout) {

        List<string> parts = [];
        foreach (string direction in new[] { "up", "left", "down", "right", "negative", "positive" }) {

            string[] names = bindings.Where(binding => binding.Part.Equals(direction,
                StringComparison.OrdinalIgnoreCase)).Select(binding => ControlName(binding.Path, layout)).Distinct().ToArray();
            if (names.Length > 0) {

                parts.Add(string.Join("/", names));

            }

        }
        string composite = string.Join("・", parts);
        string[] single = bindings.Where(binding => binding.Part.Length == 0).Select(binding => ControlName(binding.Path,
            layout)).Distinct().ToArray();
        string[] all = composite.Length > 0 ? [composite, .. single] : single;
        return all.Length > 0 ? string.Join(" / ", all) : "未割当";

    }
    /// <summary>
    /// Controlの識別名をキー名、マウス操作名、Padの刻印へ変換する。
    /// </summary>
    /// <param name="path">検証済みのBinding Path</param>
    /// <param name="layout">機種の刻印</param>
    /// <returns>Controlの表示名</returns>
    private static string ControlName(string path, GamepadLayout? layout) {

        string control = path[(path.IndexOf('/') + 1)..].ToLowerInvariant();
        if (path.StartsWith("<Gamepad>", StringComparison.OrdinalIgnoreCase)) {

            int index = Array.IndexOf(PadControls, control);
            string[] names = layout switch {

                GamepadLayout.Xbox => Xbox,
                GamepadLayout.PlayStation => PlayStation,
                GamepadLayout.Nintendo => Nintendo,
                _ => Generic

            };
            if (index >= 0) {

                return names[index];

            }

        }
        return control switch {

            "leftbutton" => "左クリック", "rightbutton" => "右クリック", "middlebutton" => "ホイール押込",
            "delta" => "マウス", "leftstick" => "左スティック", "rightstick" => "右スティック",
            "dpadup" => "十字↑", "dpaddown" => "十字↓", "dpadleft" => "十字←", "dpadright" => "十字→",
            "space" => "Space", "tab" => "Tab", "enter" => "Enter", "escape" => "Esc",
            "leftshift" => "左Shift", "rightshift" => "右Shift",
            "uparrow" => "↑", "downarrow" => "↓", "leftarrow" => "←", "rightarrow" => "→",
            _ => control.Length == 1 ? control.ToUpperInvariant() : control

        };

    }

}
