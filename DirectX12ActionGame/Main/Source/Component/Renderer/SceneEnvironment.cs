using Seisei3DActionGame.Data;
using Seisei3DActionGame.Framework;
using Seisei3DActionGame.Assets;

namespace Seisei3DActionGame.Rendering;

/// <summary>
/// Sceneが使う空と霧のAssetを準備し、SceneManagerが選択する環境設定を保持する。
/// </summary>
[SceneComponent("SceneEnvironment")]
public sealed class SceneEnvironment : Component, IAssetPreparation, IScenePreparation {

    /// <summary>
    /// 環境設定JSONのPathを保持する。
    /// </summary>
    [SerializeField]
    private string settings = string.Empty;

    /// <summary>
    /// 読み込んだ環境設定を保持する。
    /// </summary>
    private EnvironmentSettings? _settings;
    /// <summary>
    /// 空のTextureが読み込まれ、環境の反映を要求できるかを保持する。
    /// </summary>
    private bool _prepared;

    /// <summary>
    /// Sceneの表示開始に必要な準備が完了したかを取得する。
    /// </summary>
    bool IScenePreparation.IsPrepared => _prepared;

    /// <summary>
    /// 開始済みで、ObjectとComponentの両方が有効な環境かを取得する。
    /// </summary>
    internal bool IsActive => IsEffectivelyActive;
    /// <summary>
    /// 描画直前にSceneManagerが選択できる、準備済みの環境設定を取得する。
    /// </summary>
    internal EnvironmentSettings? PreparedSettings => _prepared ? _settings : null;

    /// <summary>
    /// 設定を検証し、空の画像を既存Loaderへ非同期要求する。
    /// </summary>
    public override void Start() {

        _settings = DataSerializer.Load<EnvironmentSettings>(Assets, settings);
        _settings.Validate();
        if (_settings.SkyboxTexture.Length > 0) {

            Assets.LoadTextureAsync(_settings.SkyboxTexture);

        }
        Scene.GetComponents<AssetPreloader>().FirstOrDefault()?.RegisterPreparation(this);

    }
    /// <summary>
    /// CPU Decodeの完了を確認し、SceneManagerが反映する環境を準備する。
    /// </summary>
    /// <param name="deltaSeconds">経過秒数</param>
    public override void Update(float deltaSeconds) {

        TryPrepare();

    }
    /// <summary>
    /// 空のTextureの準備を待ち、Coreへの反映をSceneManagerへ任せる。
    /// </summary>
    /// <returns>有効な環境の準備が完了していればtrue</returns>
    public bool TryPrepare() {

        if (!IsEffectivelyActive) {

            return true;

        }
        if (_prepared || _settings is null) {

            return _prepared;

        }
        if (_settings.SkyboxTexture.Length > 0) {

            Assets.ThrowIfTextureLoadFailed(_settings.SkyboxTexture);
            if (!Assets.IsTextureLoaded(_settings.SkyboxTexture)) {

                return false;

            }

        }
        _prepared = true;
        return true;

    }

}
