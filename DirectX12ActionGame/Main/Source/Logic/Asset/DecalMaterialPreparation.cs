using Seisei3DActionGame.Native;
using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Assets;

/// <summary>
/// 投影Materialの画像DecodeとGPU準備を既存Loaderの完了条件へ含める。
/// </summary>
internal sealed class DecalMaterialPreparation : IAssetPreparation {

    /// <summary>
    /// 非同期Decodeと共有素材の所有元を保持する。
    /// </summary>
    private readonly AssetManager _assets;
    /// <summary>
    /// GPU準備先のCoreを保持する。
    /// </summary>
    private readonly CoreRuntime _core;
    /// <summary>
    /// 生成済みの共有Materialを保持する。
    /// </summary>
    private readonly Material _material;

    /// <summary>
    /// Materialを読み、参照画像のDecodeを開始する。
    /// </summary>
    /// <param name="assets">共有Assetの所有元</param>
    /// <param name="core">GPU準備先</param>
    /// <param name="path">MaterialのPack内Path</param>
    internal DecalMaterialPreparation(AssetManager assets, CoreRuntime core, string path) {

        _assets = assets;
        _core = core;
        _material = assets.LoadMaterial(path);
        foreach (string texture in _material.Textures.Values) {

            assets.LoadTextureAsync(texture);

        }

    }

    /// <summary>
    /// Decode完了後にMain ThreadでTextureと投影用PSOを確定する。
    /// </summary>
    /// <returns>準備が完了したらtrue</returns>
    public bool TryPrepare() {

        foreach (string texture in _material.Textures.Values) {

            _assets.ThrowIfTextureLoadFailed(texture);
            if (!_assets.IsTextureLoaded(texture)) {

                return false;

            }

        }
        _material.PrepareForDecal(_core);
        return true;

    }

}
