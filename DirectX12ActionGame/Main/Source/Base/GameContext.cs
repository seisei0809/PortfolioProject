using Seisei3DActionGame.Assets;
using Seisei3DActionGame.Native;
using Seisei3DActionGame.UI;

namespace Seisei3DActionGame.Framework;

/// <summary>
/// Core Runtime、AssetManager、SceneManager、Input、UIBoardをComponent間で共有する。
/// </summary>
public sealed class GameContext {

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
    /// <summary>
    /// Game Loop終了要求が出ているかを取得する。
    /// </summary>
    public bool ExitRequested { get; private set; }

    /// <summary>
    /// Game Loopの終了を要求する。
    /// </summary>
    public void RequestExit() => ExitRequested = true;

    /// <summary>
    /// 検証済みBuilderの値を、このGameContextへ固定する。
    /// </summary>
    /// <param name = "builder">必須項目を確認した構築設定</param>
    private GameContext(Builder builder) {

        CoreRuntime core = builder.Core;
        AssetManager assets = builder.Assets;
        SceneManager sceneManager = builder.SceneManager;
        Input input = builder.Input;
        float referenceWidth = builder.ReferenceWidth;
        float referenceHeight = builder.ReferenceHeight;
        Core = core ?? throw new ArgumentNullException(nameof(core));
        Assets = assets ?? throw new ArgumentNullException(nameof(assets));
        SceneManager = sceneManager ?? throw new ArgumentNullException(nameof(sceneManager));
        Input = input ?? throw new ArgumentNullException(nameof(input));
        UIBoard = new UIBoard(referenceWidth, referenceHeight);

    }

    /// <summary>
    /// Core・Scene・入力とUI基準を名前付きで組み立てる。
    /// </summary>
    public sealed class Builder {

        /// <summary>
        /// Native機能の呼び出しを管理するCoreRuntimeを保持する。
        /// </summary>
        private CoreRuntime? _core;
        /// <summary>
        /// Pack内のAssetと描画Resourceの取得口を保持する。
        /// </summary>
        private AssetManager? _assets;
        /// <summary>
        /// 構築に必要なSceneManagerを保持する。
        /// </summary>
        private SceneManager? _sceneManager;
        /// <summary>
        /// 移動意図と先行入力を読み取る契約を保持する。
        /// </summary>
        private Input? _input;
        /// <summary>
        /// ReferenceWidthを明示的に指定したかを保持する。
        /// </summary>
        private bool _hasReferenceWidth;
        /// <summary>
        /// ReferenceHeightを明示的に指定したかを保持する。
        /// </summary>
        private bool _hasReferenceHeight;

        /// <summary>
        /// Native Resourceを確定するCore Runtimeを保持する。
        /// </summary>
        internal CoreRuntime Core => _core!;
        /// <summary>
        /// Pack内のAssetを取得する管理部品を保持する。
        /// </summary>
        internal AssetManager Assets => _assets!;
        /// <summary>
        /// SceneManagerとして使用する構築値を保持する。
        /// </summary>
        internal SceneManager SceneManager => _sceneManager!;
        /// <summary>
        /// 先行入力と移動意図を読み取る入力契約を保持する。
        /// </summary>
        internal Input Input => _input!;
        /// <summary>
        /// ReferenceWidthとして使用する構築値を保持する。
        /// </summary>
        internal float ReferenceWidth { get; private set; }
        /// <summary>
        /// ReferenceHeightとして使用する構築値を保持する。
        /// </summary>
        internal float ReferenceHeight { get; private set; }

        /// <summary>
        /// Native Resourceを確定するCore Runtimeを指定する。
        /// </summary>
        /// <param name = "value">Native Resourceを確定するCore Runtime</param>
        /// <returns>このBuilder</returns>
        public Builder WithCore(CoreRuntime value) {

            _core = value;
            return this;

        }
        /// <summary>
        /// Pack内のAssetを取得する管理部品を指定する。
        /// </summary>
        /// <param name = "value">Pack内のAssetを取得する管理部品</param>
        /// <returns>このBuilder</returns>
        public Builder WithAssets(AssetManager value) {

            _assets = value;
            return this;

        }
        /// <summary>
        /// SceneManagerとして使用する構築値を指定する。
        /// </summary>
        /// <param name = "value">SceneManagerとして使用する構築値</param>
        /// <returns>このBuilder</returns>
        public Builder WithSceneManager(SceneManager value) {

            _sceneManager = value;
            return this;

        }
        /// <summary>
        /// 先行入力と移動意図を読み取る入力契約を指定する。
        /// </summary>
        /// <param name = "value">先行入力と移動意図を読み取る入力契約</param>
        /// <returns>このBuilder</returns>
        public Builder WithInput(Input value) {

            _input = value;
            return this;

        }
        /// <summary>
        /// ReferenceWidthとして使用する構築値を指定する。
        /// </summary>
        /// <param name = "value">ReferenceWidthとして使用する構築値</param>
        /// <returns>このBuilder</returns>
        public Builder WithReferenceWidth(float value) {

            ReferenceWidth = value;
            _hasReferenceWidth = true;
            return this;

        }
        /// <summary>
        /// ReferenceHeightとして使用する構築値を指定する。
        /// </summary>
        /// <param name = "value">ReferenceHeightとして使用する構築値</param>
        /// <returns>このBuilder</returns>
        public Builder WithReferenceHeight(float value) {

            ReferenceHeight = value;
            _hasReferenceHeight = true;
            return this;

        }
        /// <summary>
        /// 不足項目をまとめて検証し、構築値を固定する。
        /// </summary>
        /// <returns>検証済みのGameContext</returns>
        public GameContext Build() => new(Validate());

        /// <summary>
        /// 互換起動口でも必須項目を同じ規則で検証する。
        /// </summary>
        /// <returns>検証済み構築設定</returns>
        internal Builder Validate() {

            List<string> missing = [];
            if (_core is null) {

                missing.Add(nameof(Core));

            }

            if (_assets is null) {

                missing.Add(nameof(Assets));

            }

            if (_sceneManager is null) {

                missing.Add(nameof(SceneManager));

            }

            if (_input is null) {

                missing.Add(nameof(Input));

            }

            if (!_hasReferenceWidth) {

                missing.Add(nameof(ReferenceWidth));

            }

            if (!_hasReferenceHeight) {

                missing.Add(nameof(ReferenceHeight));

            }

            if (missing.Count > 0) {

                throw new InvalidOperationException("GameContext.Builder missing: " + string.Join(", ", missing));

            }

            return this;

        }

    }

}
