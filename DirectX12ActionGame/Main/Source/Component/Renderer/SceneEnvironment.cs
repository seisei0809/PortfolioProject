using Seisei3DActionGame.Data;
using System.Text.Json;
using Seisei3DActionGame.Framework;
using Seisei3DActionGame.Assets;

namespace Seisei3DActionGame.Rendering;

/// <summary>
/// Sceneが使う環境Assetを準備し、CoreのSkyboxとFogへ適用する。
/// </summary>
[SceneComponent("SceneEnvironment")]
public sealed class SceneEnvironment : Component, IAssetPreparation {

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
    /// TextureのGPU準備を含め設定済みかを保持する。
    /// </summary>
    private bool _applied;

    /// <summary>
    /// 設定を検証し、空の画像を既存Loaderへ非同期要求する。
    /// </summary>
    public override void Start() {

        _settings = DataValidation.Required(JsonSerializer.Deserialize<EnvironmentSettings>(Assets.ReadText(settings), new JsonSerializerOptions { PropertyNameCaseInsensitive = true }), "Scene environment is empty.");
        _settings.Validate();
        if (_settings.SkyboxTexture.Length > 0) {

            Assets.LoadTextureAsync(_settings.SkyboxTexture);

        }
        Scene.GetComponents<AssetPreloader>().FirstOrDefault()?.RegisterPreparation(this);

    }
    /// <summary>
    /// CPU Decode完了後だけMain Threadで環境を反映する。
    /// </summary>
    /// <param name="deltaSeconds">経過秒数</param>
    public override void Update(float deltaSeconds) {

        TryPrepare();

    }
    /// <summary>
    /// GPU TextureとPSOの準備まで既存Loaderの完了条件へ含める。
    /// </summary>
    /// <returns>環境を適用済みならtrue</returns>
    public bool TryPrepare() {

        if (!IsEffectivelyActive) {

            return true;

        }
        if (_applied || _settings is null) {

            return _applied;

        }
        if (_settings.SkyboxTexture.Length > 0) {

            Assets.ThrowIfTextureLoadFailed(_settings.SkyboxTexture);
            if (!Assets.IsTextureLoaded(_settings.SkyboxTexture)) {

                return false;

            }

        }
        Core.SetEnvironment(_settings);
        _applied = true;
        return true;

    }
    /// <summary>
    /// Scene破棄時に次Sceneへ環境を残さない。
    /// </summary>
    public override void OnDestroy() {

        OnActiveStateChanged(false);

    }

    /// <summary>
    /// Sceneが非表示になると環境も解除する。
    /// </summary>
    /// <param name="active">Scene ObjectとComponentの有効状態</param>
    protected override void OnActiveStateChanged(bool active) {

        if (!active && _applied) {

            Core.SetEnvironment(new EnvironmentSettings { FogEnabled = false });
            _applied = false;

        }

    }

}
