
namespace Seisei3DActionGame.Application;

/// <summary>
/// ステージと属性の組で、最速時間とノーダメージ達成を保存する。
/// </summary>
internal sealed class StageRecordStore {

    /// <summary>
    /// ゲーム名キーの読み書き先を保持する。
    /// </summary>
    private readonly RegistryUserData data;
    /// <summary>
    /// ステージと属性ごとの確定済み記録を保持する。
    /// </summary>
    private readonly Dictionary<string, Dictionary<string, StageClearRecord>> records;

    /// <summary>
    /// レジストリの保存先を受け取り、検証済みの記録を読む。
    /// </summary>
    /// <param name="data">ユーザー用レジストリの保存先</param>
    internal StageRecordStore(RegistryUserData data) {

        this.data = data;
        try {

            records = data.Read(RegistryUserData.RecordsValue) is byte[] binary ? StageRecordsBinaryCodec.Decode(binary) : [];
            if (records.Values.Any(items => items is null || items.Values.Any(item => item is null || !float.IsFinite(item.Seconds) || item.Seconds <= 0))) {

                records.Clear();

            }

        }
        catch (Exception exception) when (exception is IOException or InvalidDataException or UnauthorizedAccessException or System.Security.SecurityException) {

            records = [];
            Seisei3DActionGame.Debugging.Debug.Log("クリア記録を初期化しました: " + exception.Message);

        }

    }
    /// <summary>
    /// 指定したステージと属性の記録を取得する。
    /// </summary>
    /// <param name="stage">ステージID</param>
    /// <param name="element">属性ID</param>
    /// <returns>未達成ならnull</returns>
    internal StageClearRecord? Find(string stage, string element) => records.TryGetValue(stage,
        out var items) && items.TryGetValue(element, out var record) ? record : null;
    /// <summary>
    /// 勝利だけを記録し、最速時間と一度でも達成したノーダメージを独立して更新する。
    /// </summary>
    /// <param name="stage">ステージID</param>
    /// <param name="element">属性ID</param>
    /// <param name="seconds">操作可能だった経過秒数</param>
    /// <param name="noDamage">実際に受けたHP損失が0だったか</param>
    /// <returns>保存できたか</returns>
    internal bool Record(string stage, string element, float seconds, bool noDamage) {

        if (!float.IsFinite(seconds) || seconds <= 0) {

            data.ReportFailure(UserDataOperation.Save);
            return false;

        }
        StageClearRecord? before = Find(stage, element);
        Dictionary<string, Dictionary<string, StageClearRecord>> updated = new(records);
        Dictionary<string, StageClearRecord> items = records.TryGetValue(stage, out var current) ? new(current) : [];
        items[element] = new StageClearRecord(Math.Min(before?.Seconds ?? seconds, seconds), noDamage || before?.NoDamage == true);
        updated[stage] = items;
        try {

            // 書き込み成功後にだけ、画面へ返す記録も確定する。
            data.Write(RegistryUserData.RecordsValue, StageRecordsBinaryCodec.Encode(updated));
            records[stage] = items;
            return true;

        }
        catch (Exception exception) when (exception is IOException or InvalidDataException or UnauthorizedAccessException or System.Security.SecurityException) {

            data.ReportFailure(UserDataOperation.Save);
            Console.Error.WriteLine("クリア記録の保存に失敗しました: " + exception.Message);
            return false;

        }

    }

    /// <summary>
    /// ステージ記録の保存値だけを削除する。既定値は書き戻さない。
    /// </summary>
    /// <returns>削除できたか</returns>
    internal bool Delete() {

        try {

            data.Delete(RegistryUserData.RecordsValue);
            records.Clear();
            return true;

        }
        catch (Exception exception) when (exception is IOException or InvalidDataException or UnauthorizedAccessException or System.Security.SecurityException) {

            data.ReportFailure(UserDataOperation.Delete);
            Console.Error.WriteLine("クリア記録の削除に失敗しました: " + exception.Message);
            return false;

        }

    }

}

/// <summary>
/// 一つのステージと属性のクリア記録を表す。
/// </summary>
/// <param name="Seconds">最短の経過秒数</param>
/// <param name="NoDamage">ノーダメージを一度でも達成したか</param>
internal sealed record StageClearRecord(float Seconds, bool NoDamage);
