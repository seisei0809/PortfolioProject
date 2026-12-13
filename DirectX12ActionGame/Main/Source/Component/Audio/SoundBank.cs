using Seisei3DActionGame.Assets;
using Seisei3DActionGame.Data;
using Seisei3DActionGame.Framework;

namespace Seisei3DActionGame.Audio;

/// <summary>
/// 共通Sceneで音の登録表と再生Sourceを所有し、最初のロードへ準備を含める。
/// </summary>
[SceneComponent("SoundBank")]
public sealed class SoundBank : Component, IAssetPreparation {

    /// <summary>
    /// 音の登録表のPathを保持する。
    /// </summary>
    [SerializeField]
    private string catalog = string.Empty;

    /// <summary>
    /// このComponentが生成した共有再生担当を保持する。
    /// </summary>
    private SoundPlayer? player;

    /// <summary>
    /// 登録表を読み、共通の再生先とLoaderへ接続する。
    /// </summary>
    public override void Start() {

        player = new SoundPlayer(Context, DataSerializer.Load<Dictionary<string, SoundCueSettings>>(Assets, catalog));
        Context.Sounds = player;
        Scene.GetComponents<AssetPreloader>().Single().RegisterPreparation(this);

    }
    /// <summary>
    /// ロード中に再生Sourceを事前準備する。
    /// </summary>
    /// <returns>全音の準備が完了したか</returns>
    public bool TryPrepare() => player?.TryPrepare() == true;
    /// <summary>
    /// 共有Sceneの時間で消音と音量の復帰を進める。
    /// </summary>
    /// <param name="deltaSeconds">経過秒数</param>
    public override void LateUpdate(float deltaSeconds) {

        if (!Context.SimulationPaused) {

            Context.Audio.TickFocus(deltaSeconds);

        }

    }
    /// <summary>
    /// 共通Scene終了時に音を止め、共有参照を解除する。
    /// </summary>
    public override void OnDestroy() {

        if (ReferenceEquals(Context.Sounds, player)) {

            Context.Sounds = null;

        }
        player?.Dispose();
        player = null;

    }

}
