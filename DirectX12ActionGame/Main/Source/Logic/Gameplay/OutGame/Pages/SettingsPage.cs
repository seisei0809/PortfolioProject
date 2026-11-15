using System.Numerics;
using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Application;

/// <summary>
/// 設定の変更を直ちに適用・保存し、失敗した変更だけを元へ戻す。
/// </summary>
internal sealed class SettingsPage : MenuPage {

    /// <summary>
    /// 各設定値の表示先を保持する。
    /// </summary>
    private readonly List<(SettingsItem Item, TextRenderer Value)> rows = [];
    /// <summary>
    /// 表示順と各項目の変更処理を保持する。
    /// </summary>
    private readonly IReadOnlyList<SettingsItem> items;
    /// <summary>
    /// 接続中の音声出力名を保持する。
    /// </summary>
    private IReadOnlyList<string> audioDevices = Array.Empty<string>();
    /// <summary>
    /// 設定を開いている間の次回機器一覧更新までの実時間を保持する。
    /// </summary>
    private float audioRefreshSeconds;

    /// <summary>
    /// 背景Sceneを維持する。
    /// </summary>
    internal override string? ContentScene => null;
    /// <summary>
    /// プレイ中の画面へ重ねる時は、黒からのフェードを使わない。
    /// </summary>
    internal override bool FadeIn => !FromGameplay;

    /// <summary>
    /// 設定を開いた元の画面がゲームプレイ側かを取得する。
    /// </summary>
    private bool FromGameplay => Services.SettingsOrigin is FrontEndPage.Battle or FrontEndPage.Tutorial or FrontEndPage.Outcome or FrontEndPage.Result;

    /// <summary>
    /// 変更可能な設定項目を組み立てる。
    /// </summary>
    /// <param name="services">設定と戻り先を持つ共有情報</param>
    internal SettingsPage(FrontEndServices services) : base(services, "settings") {

        items = UserSettingsItems.Create(() => audioDevices);

    }
    /// <summary>
    /// 設定項目と戻るを作る。タイトルから開いた時だけデータ削除を足す。戦闘を離れる操作はゲーム中のメニューに置く。
    /// </summary>
    internal override void Enter() {

        // メニューの背景は動かし続け、プレイ中だけSceneとNativeの両方を止める。
        if (FromGameplay) {

            PauseContent();
            Services.Context.SimulationPause.Set(this, true);

        }
        Services.SetBattleHud(false);
        Services.Context.Input.SetGamepadRumble(0, 0, 0.1f);
        Canvas.Rectangle("Shade");
        Canvas.Rectangle("Background").Color = new Vector4(0, 0, 0, Services.SettingsOrigin == FrontEndPage.Result ? 1 : 0.5f);
        Canvas.Text("Heading");
        foreach (SettingsItem item in items) {

            AddButton("Setting." + item.Id, () => Adjust(item, 1));
            rows.Add((item, Canvas.Text("Value." + item.Id)));

        }
        AddButton("Back", Back);
        if (Services.SettingsOrigin == FrontEndPage.Title) {

            AddButton("Delete", () => Services.Navigate(FrontEndPage.DeleteData));

        }
        RefreshAudioDevices();
        Focus();
        Refresh();

    }
    /// <summary>
    /// 編集と設定の開閉を処理する。
    /// </summary>
    /// <param name="input">設定の操作</param>
    /// <param name="deltaSeconds">実時間の経過秒数</param>
    internal override void Update(MenuInputFrame input, float deltaSeconds) {

        audioRefreshSeconds -= deltaSeconds;
        if (audioRefreshSeconds <= 0) {

            RefreshAudioDevices();
            Refresh();
            audioRefreshSeconds = 0.5f;

        }
        if (input.Settings) {

            Back();
            return;

        }
        if (input.Horizontal != 0 && SelectedIndex >= 0 && SelectedIndex < rows.Count && rows[SelectedIndex].Item.AllowsHorizontalAdjustment) {

            Adjust(rows[SelectedIndex].Item, input.Horizontal);

        }
        base.Update(input, deltaSeconds);

    }
    /// <summary>
    /// 選択値を1段階変更し、その場で適用・保存する。
    /// </summary>
    /// <param name="item">変更する項目の定義</param>
    /// <param name="direction">増減の方向</param>
    private void Adjust(SettingsItem item, int direction) {

        UserSettings previous = Services.Settings;
        UserSettings candidate = item.Change(previous, direction);
        if (candidate == previous) {

            return;

        }
        try {

            // 変更した出力先だけ接続を再確認し、他項目の変更では未接続の保存値を保つ。
            if (candidate.AudioOutputDevice != previous.AudioOutputDevice) {

                RefreshAudioDevices();
                if (candidate.AudioOutputDevice.Length > 0 && !audioDevices.Contains(candidate.AudioOutputDevice, StringComparer.Ordinal)) {

                    throw new IOException("選択された音声出力デバイスの接続が切れました。");

                }

            }
            candidate.Apply(Services.Context, previous);
            if (!Services.SettingsStore.Save(candidate)) {

                throw new IOException("設定を保存できませんでした。");

            }
            Services.Settings = candidate;
            Services.Context.Sounds?.Play("ui_select");

        }
        catch (Exception exception) {

            Console.Error.WriteLine(exception);
            // 適用途中や保存の失敗では、直前に確定した値へ変更分だけを戻す。
            try {

                previous.Apply(Services.Context, candidate);

            }
            catch (Exception restoreException) {

                throw new AggregateException("設定を適用できず、変更前の状態にも戻せませんでした。", exception, restoreException);

            }
            Services.Context.Notifications.Show("保存に失敗しました");

        }
        Refresh();

    }
    /// <summary>
    /// 開いたまま接続された出力先も選択肢へ反映する。
    /// </summary>
    private void RefreshAudioDevices() {

        audioDevices = Services.Context.Core.GetAudioOutputDevices();

    }
    /// <summary>
    /// 確定した設定を表示へ反映する。
    /// </summary>
    private void Refresh() {

        foreach (var row in rows) {

            row.Value.Text = row.Item.Read(Services.Settings);

        }

    }
    /// <summary>
    /// 適用済みの設定を保って元の画面へ戻る。
    /// </summary>
    protected override void Back() {

        Services.Navigate(Services.ReturnPage);

    }

}
