using Seisei3DActionGame.Editor;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// ECREVIAの設定ファイルで編集できる項目と、負数を使える項目を決める。
/// </summary>
internal static class EditorSettingFields {

    /// <summary>
    /// 個別の範囲表示とダメージ表を含め、ゲーム側が公開する設定を抽出する。
    /// </summary>
    /// <param name="text">未保存の変更を含む元JSON</param>
    /// <param name="labels">公開した項目と表示名の対応</param>
    /// <param name="damageFile">攻撃名をキーとするダメージ表か</param>
    /// <returns>パネルに表示する編集項目</returns>
    internal static List<EditorField> Read(string text, IReadOnlyDictionary<string, string> labels, bool damageFile = false)
        => EditorJsonDocument.Fields(text, labels, pointer => damageFile || pointer.Contains("/areaIndicators/", StringComparison.Ordinal),
            key => key is "offset" or "position" or "yaw" or "pitch" or "roll" or "rotation" or "layerRotationStep" or "finishedCrossfade");

}
