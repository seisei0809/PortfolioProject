using Microsoft.Win32;
using Seisei3DActionGame.Data;

namespace Seisei3DActionGame.Application;

/// <summary>
/// 現在のWindowsユーザーのゲーム名キーへ、保存単位ごとの難読化済みバイナリを読み書きする。
/// </summary>
internal sealed class RegistryUserData : UserDataStorage {

    /// <summary>
    /// HKCUからの相対キー名を保持する。
    /// </summary>
    private readonly string keyPath;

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
    internal override byte[]? Read(string name) {

        using RegistryKey? key = Registry.CurrentUser.OpenSubKey(keyPath);
        return key?.GetValue(name, null,
            RegistryValueOptions.DoNotExpandEnvironmentNames) is byte[] value ? UserDataEnvelope.Decode(name, value) : null;

    }
    /// <summary>
    /// 保存操作時だけキーを作り、一つの設定単位を一つの値として書き込む。
    /// </summary>
    /// <param name="name">保存値名</param>
    /// <param name="value">型別にバイナリ化した設定または記録</param>
    internal override void Write(string name, byte[] value) {

        byte[] envelope = UserDataEnvelope.Encode(name, value);
        using RegistryKey key = Registry.CurrentUser.CreateSubKey(keyPath) ?? throw new IOException("ゲームデータの保存先レジストリキーを開けませんでした。");
        key.SetValue(name, envelope, RegistryValueKind.Binary);

    }
    /// <summary>
    /// 保存値を削除し、値も子キーも残っていなければ保存先のキーも削除する。
    /// </summary>
    /// <param name="name">削除する保存値名</param>
    internal override void Delete(string name) {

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
