using Microsoft.Win32;
using Seisei3DActionGame.Data;

namespace Seisei3DActionGame.Application;

/// <summary>
/// 現在のWindowsユーザーのゲーム名キーへ、保存単位ごとの難読化済みバイナリを読み書きする。
/// </summary>
internal sealed class RegistryUserData {

    /// <summary>
    /// 設定と操作機器の保存値名を保持する。
    /// </summary>
    internal const string SettingsValue = "Settings";
    /// <summary>
    /// ステージ記録の保存値名を保持する。
    /// </summary>
    internal const string RecordsValue = "StageRecords";

    /// <summary>
    /// HKCUからの相対キー名を保持する。
    /// </summary>
    private readonly string keyPath;

    /// <summary>
    /// 保存または削除の失敗を、表示方法に依存せず通知する。
    /// </summary>
    internal event Action<UserDataOperation>? OperationFailed;

    /// <summary>
    /// 操作を呼び出した側が検出した失敗を共通の通知先へ渡す。
    /// </summary>
    /// <param name="operation">失敗した操作</param>
    internal void ReportFailure(UserDataOperation operation) => OperationFailed?.Invoke(operation);

    /// <summary>
    /// ゲーム名の保存先を選ぶ。検証では独立した子キーを指定できる。
    /// </summary>
    /// <param name="keyPath">HKCUのSoftware以下にあるゲーム用キー</param>
    internal RegistryUserData(string keyPath = @"Software\ECREVIA") {

        this.keyPath = keyPath;

    }
    /// <summary>
    /// キーを作らず保存値を読む。未保存またはバイナリ以外ならnullを返す。
    /// </summary>
    /// <param name="name">保存値名</param>
    /// <returns>復元したバイナリ、またはnull</returns>
    internal byte[]? Read(string name) {

        using RegistryKey? key = Registry.CurrentUser.OpenSubKey(keyPath);
        return key?.GetValue(name, null,
            RegistryValueOptions.DoNotExpandEnvironmentNames) is byte[] value ? UserDataEnvelope.Decode(name, value) : null;

    }
    /// <summary>
    /// 保存操作時だけキーを作り、一つの設定単位を一つの値として書き込む。
    /// </summary>
    /// <param name="name">保存値名</param>
    /// <param name="value">型別にバイナリ化した設定または記録</param>
    internal void Write(string name, byte[] value) {

        byte[] envelope = UserDataEnvelope.Encode(name, value);
        using RegistryKey key = Registry.CurrentUser.CreateSubKey(keyPath) ?? throw new IOException("ゲームデータの保存先レジストリキーを開けませんでした。");
        key.SetValue(name, envelope, RegistryValueKind.Binary);

    }
    /// <summary>
    /// 保存値を削除し、値も子キーも残っていなければ保存先のキーも削除する。
    /// </summary>
    /// <param name="name">削除する保存値名</param>
    internal void Delete(string name) {

        // 他の保存値や子キーが残る間は、保存先を維持する。
        using (RegistryKey? key = Registry.CurrentUser.OpenSubKey(keyPath, writable: true)) {

            if (key is null) {

                return;

            }
            key.DeleteValue(name, throwOnMissingValue: false);
            if (key.ValueCount != 0 || key.SubKeyCount != 0) {

                return;

            }

        }
        // 開いているHandleを閉じてから、空になったキーだけを削除する。
        Registry.CurrentUser.DeleteSubKey(keyPath, throwOnMissingSubKey: false);

    }

}
