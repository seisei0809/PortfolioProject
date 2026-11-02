using Seisei3DActionGame.Native;
using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Assets;

/// <summary>
/// 共通ロードでMaterialと参照Textureを準備し、Native Resourceまで確定する。
/// </summary>
internal sealed class MaterialAssetPreparation : IAssetPreparation {

    /// <summary>
    /// MaterialとTextureの読込口を保持する。
    /// </summary>
    private readonly AssetManager assetManager;
    /// <summary>
    /// Resourceを確定するCoreを保持する。
    /// </summary>
    private readonly CoreRuntime runtime;
    /// <summary>
    /// 準備するMaterialのPathを保持する。
    /// </summary>
    private readonly string assetPath;

    /// <summary>
    /// 共有する読込口と準備対象を受け取る。
    /// </summary>
    /// <param name="assets">Materialの読込口</param>
    /// <param name="core">Native Resourceの生成先</param>
    /// <param name="path">MaterialのAsset Path</param>
    internal MaterialAssetPreparation(AssetManager assets, CoreRuntime core, string path) {

        assetManager = assets;
        runtime = core;
        assetPath = path;

    }
    /// <summary>
    /// Textureの準備を待ってから、Main ThreadでMaterialを確定する。
    /// </summary>
    /// <returns>準備できたらtrue</returns>
    public bool TryPrepare() {

        Material material = assetManager.LoadMaterial(assetPath);
        foreach (string texture in material.Textures.Values) {

            assetManager.ThrowIfTextureLoadFailed(texture);
            if (!assetManager.IsTextureLoaded(texture)) {

                return false;

            }

        }
        material.Bind(runtime);
        return true;

    }

}
