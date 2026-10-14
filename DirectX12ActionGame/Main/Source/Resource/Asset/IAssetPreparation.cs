namespace Seisei3DActionGame.Assets;

/// <summary>
/// 非同期Assetの完了後にMain Threadで行う表示Resourceの準備を表す。
/// </summary>
public interface IAssetPreparation {

    /// <summary>
    /// 準備を進め、Coreの更新まで含めて利用可能になったか返す。
    /// </summary>
    /// <returns>準備完了ならtrue</returns>
    bool TryPrepare();

}

