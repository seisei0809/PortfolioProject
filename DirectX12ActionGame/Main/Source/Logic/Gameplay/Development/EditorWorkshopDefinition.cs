using Seisei3DActionGame.Editor;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 調整可能なボスと、GUIへ公開する設定キーを定義する。
/// </summary>
internal sealed class EditorWorkshopDefinition {

    /// <summary>
    /// 選択できるボスの定義を取得または設定する。
    /// </summary>
    public EditorBossDefinition[] Bosses { get; set; } = [];
    /// <summary>
    /// 編集可能な設定キーと日本語表示名を取得または設定する。
    /// </summary>
    public Dictionary<string, string> EditableFields { get; set; } = [];

    /// <summary>
    /// IDEの出力先からECREVIAの開発元を見つけ、汎用の編集ワークスペースを開く。
    /// </summary>
    /// <returns>開発元のAssetsへの接続</returns>
    internal static EditorAssetWorkspace OpenWorkspace() {

        DirectoryInfo? directory = new(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "Main.csproj"))) {

            directory = directory.Parent;

        }
        if (directory is null) {

            throw new DirectoryNotFoundException("Editorは開発側のMainプロジェクトから起動してください。");

        }
        return new EditorAssetWorkspace(Path.Combine(directory.FullName, "Assets"));

    }

}
