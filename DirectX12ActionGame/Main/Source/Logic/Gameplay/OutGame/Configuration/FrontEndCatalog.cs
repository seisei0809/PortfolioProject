using Seisei3DActionGame.Assets;
using Seisei3DActionGame.Data;

namespace Seisei3DActionGame.Application;

/// <summary>
/// 選択画面へ表示するステージ枠と、設定された接続先。
/// </summary>
internal sealed class StageDefinition {

    /// <summary>
    /// 保存と選択に使う識別子を取得する。
    /// </summary>
    public string Id { get; set; } = string.Empty;
    /// <summary>
    /// ステージ名を取得する。
    /// </summary>
    public string Name { get; set; } = string.Empty;
    /// <summary>
    /// 選択時に表示する難易度を取得する。
    /// </summary>
    public string Difficulty { get; set; } = "C";
    /// <summary>
    /// 遊び方の種類を取得する。通常戦闘またはチュートリアル。
    /// </summary>
    public StageKind Kind { get; set; } = StageKind.Battle;
    /// <summary>
    /// 風景カット列の識別子を取得または設定する。
    /// </summary>
    public string Preview { get; set; } = string.Empty;
    /// <summary>
    /// 出撃先のScene Assetを取得する。
    /// </summary>
    public string Scene { get; set; } = string.Empty;
    /// <summary>
    /// このステージのBGMの登録名を取得する。空なら無音。
    /// </summary>
    public string Music { get; set; } = string.Empty;

    /// <summary>
    /// Packの出撃先と有効な背景カット列が両方揃ったかを取得または設定する。
    /// </summary>
    internal bool Available { get; set; }
    /// <summary>
    /// 出撃後に開く画面を取得する。
    /// </summary>
    internal FrontEndPage PlayPage => Kind == StageKind.Tutorial ? FrontEndPage.Tutorial : FrontEndPage.Battle;
    /// <summary>
    /// 最短時間とノーダメージの記録を残し、結果に表示するかを取得する。
    /// </summary>
    internal bool KeepsRecords => Kind == StageKind.Battle;

}

/// <summary>
/// タイトルと選択画面の接続情報をPackから読み込む。
/// </summary>
internal sealed class FrontEndCatalog {

    /// <summary>
    /// タイトルへ表示する作品名を取得する。
    /// </summary>
    public string Title { get; set; } = string.Empty;
    /// <summary>
    /// 背景プレビューのScene Assetを取得する。
    /// </summary>
    public string PreviewScene { get; set; } = string.Empty;
    /// <summary>
    /// 選択肢の元となるPlayer Profileを取得する。
    /// </summary>
    public string PlayerProfile { get; set; } = string.Empty;
    /// <summary>
    /// 選択できるステージ一覧を取得する。
    /// </summary>
    public List<StageDefinition> Stages { get; set; } = [];
    /// <summary>
    /// 属性選択画面の右側パネルと一覧の表示設定を取得または設定する。
    /// </summary>
    public ElementPanelLayout? ElementPanel { get; set; }

    /// <summary>
    /// ステージ枠を読み、出撃先と背景の設定から利用可能状態を確定する。
    /// </summary>
    /// <param name="assets">Packの読込口</param>
    /// <returns>検証済みの接続情報</returns>
    internal static FrontEndCatalog Load(AssetManager assets) {

        FrontEndCatalog result = DataSerializer.Load<FrontEndCatalog>(assets, "FrontEnd/Catalog.json");
        if (string.IsNullOrWhiteSpace(result.Title) || result.Stages.Count == 0 || !assets.Exists(result.PreviewScene) || !assets.Exists(result.PlayerProfile)) {

            throw new InvalidDataException("画面カタログの設定が不足しています。");

        }
        ElementPanelLayout panel = result.ElementPanel ?? throw new InvalidDataException("画面カタログにはelementPanelの設定が必要です。");
        SettingsValidation.Number(panel.RevealSeconds, "elementPanel.revealSeconds", inclusiveMinimum: false);
        SettingsValidation.Number(panel.DotSelectedSize, "elementPanel.dotSelectedSize", inclusiveMinimum: false);
        SettingsValidation.Number(panel.RowIndent, "elementPanel.rowIndent");
        SettingsValidation.Number(panel.RevealRise, "elementPanel.revealRise");
        SettingsValidation.Number(panel.UnselectedAlpha, "elementPanel.unselectedAlpha", maximum: 1);
        SettingsValidation.Number(panel.UnderlineAlpha, "elementPanel.underlineAlpha", maximum: 1);
        if (result.Stages.Select(stage => stage.Id).Distinct(StringComparer.Ordinal).Count() != result.Stages.Count || result.Stages.Any(stage => string.IsNullOrWhiteSpace(stage.Id) || string.IsNullOrWhiteSpace(stage.Name) || !Enum.IsDefined(stage.Kind) || stage.Difficulty is not ("C" or "B" or "A" or "S"))) {

            throw new InvalidDataException("ステージ一覧に不正または重複した項目があります。");

        }
        // 未設定の枠をエラーにせず、実在する出撃先と有効なカット列が揃った枠だけを開く。
        Dictionary<string, PreviewSequence> previews = PreviewSequence.Load(assets);
        foreach (StageDefinition stage in result.Stages) {

            stage.Available = !string.IsNullOrWhiteSpace(stage.Scene) && assets.Exists(stage.Scene)
                && !string.IsNullOrWhiteSpace(stage.Preview) && previews.ContainsKey(stage.Preview);

        }
        return result;

    }

}
