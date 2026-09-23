using Seisei3DActionGame.Assets;
using Seisei3DActionGame.Native;
using Seisei3DActionGame.UI;

namespace Seisei3DActionGame.Framework;

/// <summary>
/// Core Runtime、AssetManager、SceneManager、Input、UIBoardをComponent間で共有する。
/// </summary>
public sealed class GameContext
{
    /// <summary>
    /// GameContextを初期化する。
    /// </summary>
    /// <param name="core">Native Core Runtime</param>
    /// <param name="assets">Assetの読込元</param>
    /// <param name="sceneManager">Sceneの切替とLifecycleを管理するSceneManager</param>
    /// <param name="referenceWidth">UI Reference Resolutionの幅（pixel）</param>
    /// <param name="referenceHeight">UI Reference Resolutionの高さ（pixel）</param>
    public GameContext(
        CoreRuntime core,
        AssetManager assets,
        SceneManager sceneManager,
        float referenceWidth,
        float referenceHeight)
    {
        Core = core ?? throw new ArgumentNullException(nameof(core));
        Assets = assets ?? throw new ArgumentNullException(nameof(assets));
        SceneManager = sceneManager ?? throw new ArgumentNullException(nameof(sceneManager));
        Input = new Input(core);
        UIBoard = new UIBoard(referenceWidth, referenceHeight);
    }

    /// <summary>
    /// Coreを取得する。
    /// </summary>
    public CoreRuntime Core { get; }
    /// <summary>
    /// Assetsを取得する。
    /// </summary>
    public AssetManager Assets { get; }
    /// <summary>
    /// Scene Managerを取得する。
    /// </summary>
    public SceneManager SceneManager { get; }
    /// <summary>
    /// Inputを取得する。
    /// </summary>
    public Input Input { get; }
    /// <summary>
    /// UIBoardを取得する。
    /// </summary>
    public UIBoard UIBoard { get; }
}
