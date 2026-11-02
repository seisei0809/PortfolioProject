namespace Seisei3DActionGame.Assets;

/// <summary>
/// Effekseer EffectをMain Threadで読み込み、AssetManagerのCacheへ入れる準備処理を表す。
/// </summary>
internal sealed class EffekseerPreparation : IAssetPreparation {

    /// <summary>
    /// 読込先のAssetManagerを保持する。
    /// </summary>
    private readonly AssetManager _assets;
    /// <summary>
    /// 読み込むEffect FileのPack内Pathを保持する。
    /// </summary>
    private readonly string _path;

    /// <summary>
    /// EffekseerPreparationを初期化する。
    /// </summary>
    /// <param name = "assets">読込先のAssetManager</param>
    /// <param name = "path">Pack内のEffect File Path</param>
    internal EffekseerPreparation(AssetManager assets, string path) {

        _assets = assets;
        _path = path;

    }

    /// <summary>
    /// Effectを読み込み、完了を知らせる。
    /// </summary>
    /// <returns>読み込めたらtrue。失敗時は例外を投げる</returns>
    public bool TryPrepare() {

        _assets.TryLoadEffekseer(_path);
        return true;

    }

}
