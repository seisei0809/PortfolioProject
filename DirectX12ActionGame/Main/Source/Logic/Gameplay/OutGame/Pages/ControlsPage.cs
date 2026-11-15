using System.Numerics;
using Seisei3DActionGame.Framework;
using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Application;

/// <summary>
/// 接続機器を実時間で列挙し、使用する機器の選択と、その機器の操作方法を表示する。
/// </summary>
internal sealed class ControlsPage : MenuPage {

    /// <summary>
    /// 現在列挙されている選択肢を保持する。先頭はKeyboard/Mouse。
    /// </summary>
    private readonly List<(string Identity, string Name, GamepadLayout? Layout)> devices = [];
    /// <summary>
    /// 保存前の候補の機器名を表示する文字を保持する。
    /// </summary>
    private TextRenderer? deviceName;
    /// <summary>
    /// 切断状態と保存失敗だけを表示する文字を保持する。
    /// </summary>
    private TextRenderer? status;
    /// <summary>
    /// 操作名に対応する表示欄を保持する。
    /// </summary>
    private readonly List<TextRenderer> bindings = [];
    /// <summary>
    /// 接続・切断・選択の変化を見分けるための直前の状態を保持する。
    /// </summary>
    private string signature = string.Empty;
    /// <summary>
    /// 保存するまでは入力へ適用しない機器の候補を保持する。
    /// </summary>
    private string draftIdentity;
    /// <summary>
    /// 切断中の候補の名前と刻印を保持する。
    /// </summary>
    private GamepadDeviceInfo? draftInfo;
    /// <summary>
    /// メニューから開いたかを保持する。trueなら開いた画面のSceneと曲を保ち、閉じるとメニューへ戻る。
    /// </summary>
    private readonly bool fromPause;

    /// <summary>
    /// この画面で開始するBGMを取得する。ゲーム中は戦闘の曲を続ける。
    /// </summary>
    internal override string? Music => fromPause ? null : "menu";
    /// <summary>
    /// 背景Sceneを取得する。ゲーム中はプレイ中のSceneを止めたまま保つ。
    /// </summary>
    internal override string? ContentScene => fromPause ? null : base.ContentScene;
    /// <summary>
    /// ゲーム中はプレイ中の画面へ重ねるので、黒からのフェードを使わない。
    /// </summary>
    internal override bool FadeIn => !fromPause;

    /// <summary>
    /// 操作方法の共有情報を受け取る。
    /// </summary>
    /// <param name="services">選択機器と設定の接続先</param>
    /// <param name="fromPause">メニューから開いたか</param>
    internal ControlsPage(FrontEndServices services, bool fromPause = false) : base(services, "controls") {

        this.fromPause = fromPause;
        draftIdentity = services.Context.Input.SelectedDeviceIdentity;
        draftInfo = services.Context.Input.SelectedGamepad;

    }
    /// <summary>
    /// 機器の切替行と、短い操作名の一覧を作る。
    /// </summary>
    internal override void Enter() {

        // プレイ中のメニューから開いた時はSceneとNativeの両方を止め、戦闘の表示を隠してから操作方法を出す。
        if (fromPause && Services.MenuPausesGameplay) {

            PauseContent();
            Services.Context.SimulationPause.Set(this, true);
            Services.SetBattleHud(false);

        }
        Canvas.Rectangle("Shade");
        Canvas.Rectangle("Background");
        Canvas.Text("Heading");
        AddButton("Device", () => Select(1));
        deviceName = Canvas.Text("DeviceName");
        status = Canvas.Text("Status");
        for (int index = 0; index < ControlHelpEntry.Standard.Count; ++index) {

            Canvas.Text($"Control.{index}.Label");
            bindings.Add(Canvas.Text($"Control.{index}.Value"));

        }
        AddButton("Save", Save);
        AddButton("Back", Back);
        Focus();
        Refresh();

    }
    /// <summary>
    /// 開いている間の接続・切断を列挙へ反映し、決定だけで候補を切り替える。
    /// </summary>
    /// <param name="input">メニュー入力</param>
    /// <param name="deltaSeconds">実時間</param>
    internal override void Update(MenuInputFrame input, float deltaSeconds) {

        if (fromPause && input.Settings) {

            Back();
            return;

        }
        Refresh();
        base.Update(input, deltaSeconds);

    }
    /// <summary>
    /// 使用機器と候補を保持したまま一覧を更新し、候補の刻印を表示する。
    /// </summary>
    private void Refresh() {

        Input source = Services.Context.Input;
        IReadOnlyList<GamepadDeviceInfo> connected = source.ConnectedGamepads;
        string state = source.SelectedDeviceIdentity + "|" + draftIdentity + "|" + string.Join("|",
            connected.Select(item => item.Identity + item.Layout + item.Name));
        if (state == signature || deviceName is null || status is null) {

            return;

        }
        signature = state;
        devices.Clear();
        devices.Add((string.Empty, "キーボード / マウス", null));
        devices.AddRange(connected.Select(item => (item.Identity, item.Name, (GamepadLayout?)item.Layout)));
        draftInfo = connected.FirstOrDefault(item => item.Identity == draftIdentity) ?? draftInfo;
        // 使用中の機器も切断中の候補へ残し、保存前ならいつでも選び直せるようにする。
        if (source.SelectedDeviceIdentity.Length > 0 && devices.All(item => item.Identity != source.SelectedDeviceIdentity)) {

            devices.Add((source.SelectedDeviceIdentity, source.SelectedGamepad?.Name ?? "コントローラー", source.SelectedGamepad?.Layout ?? GamepadLayout.Generic));

        }
        if (draftIdentity.Length > 0 && devices.All(item => item.Identity != draftIdentity)) {

            devices.Add((draftIdentity, draftInfo?.Name ?? "コントローラー", draftInfo?.Layout ?? GamepadLayout.Generic));

        }
        var candidate = devices.First(item => item.Identity == draftIdentity);
        deviceName.Text = candidate.Name;
        status.Text = draftIdentity.Length > 0 && !connected.Any(item => item.Identity == draftIdentity) ? "未接続 — 同じ機器の再接続を待っています" : string.Empty;
        for (int index = 0; index < bindings.Count; ++index) {

            bindings[index].Text = InputLabels.For(source, candidate.Layout, ControlHelpEntry.Standard[index].Action);

        }

    }
    /// <summary>
    /// 候補だけを切り替える。現在の入力機器と保存済み設定は変更しない。
    /// </summary>
    /// <param name="direction">前後の切替方向</param>
    private void Select(int direction) {

        Refresh();
        int current = devices.FindIndex(item => item.Identity == draftIdentity);
        var candidate = devices[(current + direction + devices.Count) % devices.Count];
        draftIdentity = candidate.Identity;
        draftInfo = draftIdentity.Length == 0 ? null : new GamepadDeviceInfo(-1, draftIdentity, candidate.Name,
            candidate.Layout ?? GamepadLayout.Generic, false);
        signature = string.Empty;
        Refresh();

    }
    /// <summary>
    /// 候補を保存できた時だけ使用機器を変更し、開いた元（タイトルかメニュー）へ戻る。
    /// </summary>
    private void Save() {

        UserSettings candidate = Services.Settings with { InputDevice = draftIdentity };
        if (!Services.SettingsStore.Save(candidate)) {

            return;

        }
        Services.Context.Input.SelectDevice(draftIdentity);
        Services.Settings = candidate;
        Back();

    }
    /// <summary>
    /// 開いた元へ戻る。メニューから開いた時はメニューへ、それ以外はタイトルへ戻る。
    /// </summary>
    protected override void Back() => Services.Navigate(fromPause ? FrontEndPage.Pause : FrontEndPage.Title);

}
