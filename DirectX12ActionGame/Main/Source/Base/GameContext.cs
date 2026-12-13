using Seisei3DActionGame.Assets;
using Seisei3DActionGame.Native;
using Seisei3DActionGame.UI;
using Seisei3DActionGame.Audio;
using Seisei3DActionGame.Rendering;
using Seisei3DActionGame.Physics;

namespace Seisei3DActionGame.Framework;

/// <summary>
/// Core Runtime、AssetManager、SceneManager、Input、UIBoardをComponent間で共有する。
/// </summary>
public sealed class GameContext {

    /// <summary>
    /// 共通Sceneが所有する音の再生先を保持する。
    /// </summary>
    private SoundPlayer? sounds;

    /// <summary>
    /// Native機能を呼ぶCoreRuntimeを取得する。
    /// </summary>
    public CoreRuntime Core { get; }
    /// <summary>
    /// Pack内のAssetを読むAssetManagerを取得する。
    /// </summary>
    public AssetManager Assets { get; }
    /// <summary>
    /// Scene Managerを取得する。
    /// </summary>
    public SceneManager SceneManager { get; }
    /// <summary>
    /// 入力のAction Mapを持つInputを取得する。
    /// </summary>
    public Input Input { get; }
    /// <summary>
    /// 画面のUIの基準の大きさと配置を持つUIBoardを取得する。
    /// </summary>
    public UIBoard UIBoard { get; }
    /// <summary>
    /// 画面を問わず短い通知を出すための共有先を取得する。
    /// </summary>
    public NotificationCenter Notifications { get; } = new();
    /// <summary>
    /// 全Sceneで共有する音量グループを取得する。
    /// </summary>
    public AudioMixer Audio { get; } = new();
    /// <summary>
    /// 演出のスキップの受付と早送りを取得する。
    /// </summary>
    public CinematicSkip CinematicSkip { get; } = new();
    /// <summary>
    /// 共通Sceneが所有する全画面効果の再生先を取得する。
    /// </summary>
    public ScreenEffectController? ScreenEffects { get; internal set; }
    /// <summary>
    /// 再生中の全画面効果のMaterialを掛ける順に保持する一覧を取得する。描画パイプラインがこの順にBlitで重ねる。
    /// </summary>
    public ScreenEffectStack ScreenEffectStack { get; } = new();
    /// <summary>
    /// 共通Sceneが所有する音の再生先を取得する。
    /// </summary>
    public SoundPlayer? Sounds {

        get => sounds;
        internal set {

            sounds = value;
            sounds?.PauseLoops(SimulationPaused);

        }

    }
    /// <summary>
    /// UIの実時間更新を続けたまま、Nativeの戦闘シミュレーションを停止するかを取得または設定する。
    /// </summary>
    public bool SimulationPaused => SimulationPause.IsPaused;
    /// <summary>
    /// Nativeの進行を止める所有者ごとの要求を取得する。
    /// </summary>
    public PauseRequests SimulationPause { get; } = new();
    /// <summary>
    /// 起動に必要な最小表示が準備でき、Presentしてよいかを取得または設定する。
    /// </summary>
    public bool PresentationReady { get; set; } = true;
    /// <summary>
    /// 一度でもFrameをPresentしたかを取得する。最初の表示後に重い読込を始めるために使う。
    /// </summary>
    public bool HasPresented { get; internal set; }
    /// <summary>
    /// Game Loop終了要求が出ているかを取得する。
    /// </summary>
    public bool ExitRequested { get; private set; }

    /// <summary>
    /// Nativeの命中番号とGameObjectの対応を、このContextの寿命で保持する。
    /// </summary>
    internal PhysicsBodyRegistry PhysicsBodies { get; } = new();

    /// <summary>
    /// 検証済みBuilderの値を、このGameContextへ固定する。
    /// </summary>
    /// <param name="bound">必須項目を確認した構築設定</param>
    private GameContext(BuildBound bound) {

        SimulationPause.Changed += paused => Sounds?.PauseLoops(paused);
        Core = bound.Core;
        Assets = bound.Assets;
        SceneManager = bound.SceneManager;
        Input = bound.Input;
        UIBoard = new UIBoard(bound.ReferenceWidth, bound.ReferenceHeight);

    }

    /// <summary>
    /// Game Loopの終了を要求する。
    /// </summary>
    public void RequestExit() => ExitRequested = true;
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
        /// ReferenceWidthとして使用する構築値を保持する。
        /// </summary>
        internal float ReferenceWidth { get; private set; }
        /// <summary>
        /// ReferenceHeightとして使用する構築値を保持する。
        /// </summary>
        internal float ReferenceHeight { get; private set; }

        /// <summary>
        /// Native機能を呼ぶCoreRuntimeを指定する。
        /// </summary>
        /// <param name="value">Native機能を呼ぶCoreRuntime</param>
        /// <returns>このBuilder</returns>
        public Builder WithCore(CoreRuntime value) {

            _core = value;
            return this;

        }
        /// <summary>
        /// Pack内のAssetを取得する管理部品を指定する。
        /// </summary>
        /// <param name="value">Pack内のAssetを取得する管理部品</param>
        /// <returns>このBuilder</returns>
        public Builder WithAssets(AssetManager value) {

            _assets = value;
            return this;

        }
        /// <summary>
        /// SceneManagerとして使用する構築値を指定する。
        /// </summary>
        /// <param name="value">Sceneの一覧を持つSceneManager</param>
        /// <returns>このBuilder</returns>
        public Builder WithSceneManager(SceneManager value) {

            _sceneManager = value;
            return this;

        }
        /// <summary>
        /// 先行入力と移動意図を読み取る入力契約を指定する。
        /// </summary>
        /// <param name="value">先行入力と移動意図を読み取る入力契約</param>
        /// <returns>このBuilder</returns>
        public Builder WithInput(Input value) {

            _input = value;
            return this;

        }
        /// <summary>
        /// ReferenceWidthとして使用する構築値を指定する。
        /// </summary>
        /// <param name="value">UIの基準の横幅（pixel）</param>
        /// <returns>このBuilder</returns>
        public Builder WithReferenceWidth(float value) {

            ReferenceWidth = value;
            _hasReferenceWidth = true;
            return this;

        }
        /// <summary>
        /// ReferenceHeightとして使用する構築値を指定する。
        /// </summary>
        /// <param name="value">UIの基準の縦幅（pixel）</param>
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
        /// 必須項目をすべて確認し、揃った値を構築用の値へまとめる。
        /// </summary>
        /// <returns>検証済みの構築値</returns>
        private BuildBound Validate() {

            // 揃っている場合だけ、パターン一致で各値を非nullとして取り出す。
            if (_core is { } core && _assets is { } assets && _sceneManager is { } sceneManager && _input is { } input && _hasReferenceWidth && _hasReferenceHeight) {

                return new BuildBound {
                    Core = core,
                    Assets = assets,
                    SceneManager = sceneManager,
                    Input = input,
                    ReferenceWidth = ReferenceWidth,
                    ReferenceHeight = ReferenceHeight
                };

            }

            throw new InvalidOperationException("GameContext.Builderの必須設定が不足しています: " + string.Join(", ", MissingItems()));

        }
        /// <summary>
        /// 未設定の必須項目名を、例外メッセージ用に列挙する。
        /// </summary>
        /// <returns>未設定の項目名</returns>
        private List<string> MissingItems() {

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

            return missing;

        }

    }

    /// <summary>
    /// 検証を通過したBuilderの値を、GameContextの構築へ渡す。
    /// </summary>
    private sealed class BuildBound {

        /// <summary>
        /// Native機能の呼び出しを管理するCoreRuntimeを取得する。
        /// </summary>
        internal required CoreRuntime Core { get; init; }
        /// <summary>
        /// Pack内のAssetを取得する管理部品を取得する。
        /// </summary>
        internal required AssetManager Assets { get; init; }
        /// <summary>
        /// Scene Managerを取得する。
        /// </summary>
        internal required SceneManager SceneManager { get; init; }
        /// <summary>
        /// 先行入力と移動意図を読み取る入力契約を取得する。
        /// </summary>
        internal required Input Input { get; init; }
        /// <summary>
        /// UI基準の幅を取得する。
        /// </summary>
        internal required float ReferenceWidth { get; init; }
        /// <summary>
        /// UI基準の高さを取得する。
        /// </summary>
        internal required float ReferenceHeight { get; init; }

    }

}
