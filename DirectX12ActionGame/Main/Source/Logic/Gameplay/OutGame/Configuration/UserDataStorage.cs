namespace Seisei3DActionGame.Application;

/// <summary>
/// 設定とステージ記録を、保存単位ごとのバイナリとして読み書きする保存先の共通の形。
/// 通常のゲームはレジストリ、Editorはメモリだけの保存先を使う。
/// </summary>
internal abstract class UserDataStorage {

    /// <summary>
    /// 設定と操作機器の保存値名を保持する。
    /// </summary>
    internal const string SettingsValue = "Settings";
    /// <summary>
    /// ステージ記録の保存値名を保持する。
    /// </summary>
    internal const string RecordsValue = "StageRecords";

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
    /// 保存値を読む。未保存ならnullを返す。
    /// </summary>
    /// <param name="name">保存値名</param>
    /// <returns>保存したバイナリ、またはnull</returns>
    internal abstract byte[]? Read(string name);
    /// <summary>
    /// 一つの設定単位を一つの値として書き込む。
    /// </summary>
    /// <param name="name">保存値名</param>
    /// <param name="value">型別にバイナリ化した設定または記録</param>
    internal abstract void Write(string name, byte[] value);
    /// <summary>
    /// 保存値を削除する。
    /// </summary>
    /// <param name="name">削除する保存値名</param>
    internal abstract void Delete(string name);

}
