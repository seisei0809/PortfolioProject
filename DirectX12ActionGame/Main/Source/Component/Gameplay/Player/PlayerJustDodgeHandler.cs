using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// ジャスト回避の成立・有効期間・解除と反応の配信だけを管理する。
/// </summary>
internal sealed class PlayerJustDodgeHandler {

    /// <summary>
    /// ジャスト回避の設定を保持する。
    /// </summary>
    private readonly PlayerJustDodgeSettings _settings;
    /// <summary>
    /// 世界の時間を保持する。
    /// </summary>
    private readonly WorldTime? _world;
    /// <summary>
    /// 画面演出を保持する。
    /// </summary>
    private readonly ScreenEffectController? _screens;
    /// <summary>
    /// 世界と画面が同時に有効かを判定する独立した方針を保持する。
    /// </summary>
    private readonly JustDodgeActivity _activity;
    /// <summary>
    /// 独立した反応の一覧を保持する。
    /// </summary>
    private readonly IReadOnlyList<IJustDodgeReaction> _reactions;

    /// <summary>
    /// HUDの成立表示の残り秒を取得する。
    /// </summary>
    internal float DisplayRemaining { get; private set; }
    /// <summary>
    /// 世界と画面の両方が有効かを取得する。
    /// </summary>
    internal bool Active => _activity.Active;

    /// <summary>
    /// 成立を全反応へ配る。
    /// </summary>
    /// <param name = "attacker">攻撃を発生させたCharacter</param>
    internal void Trigger(Character attacker) {

        DisplayRemaining = _settings.DisplaySeconds;
        foreach (IJustDodgeReaction reaction in _reactions) {

            reaction.Apply(attacker);

        }

    }
    /// <summary>
    /// HUD用の残り時間を実時間で進める。
    /// </summary>
    /// <param name = "deltaSeconds">このFrameで進める実時間の秒数</param>
    internal void Update(float deltaSeconds) => DisplayRemaining = MathF.Max(0.0f, DisplayRemaining - deltaSeconds);
    /// <summary>
    /// 世界時間と該当の画面効果を解除する。
    /// </summary>
    internal void Reset() {

        DisplayRemaining = 0.0f;
        _world?.Release(_settings.WitchTime.Layer);
        _screens?.Stop(_settings.ScreenEffect);

    }

    /// <summary>
    /// 検証済みBuilderの値を、このPlayerJustDodgeHandlerへ固定する。
    /// </summary>
    /// <param name = "builder">必須項目を確認した構築設定</param>
    private PlayerJustDodgeHandler(Builder builder) {

        PlayerJustDodgeSettings settings = builder.Settings;
        WorldTime? world = builder.World;
        ScreenEffectController? screens = builder.Screens;
        Func<bool> isAlive = builder.IsAlive;
        IReadOnlyList<IJustDodgeReaction> reactions = builder.Reactions;
        _settings = settings;
        _world = world;
        _screens = screens;
        _activity = new JustDodgeActivity.Builder().WithSettings(settings).WithWorld(world).WithScreens(screens).WithIsAlive(isAlive).Build();
        _reactions = reactions;

    }

    /// <summary>
    /// PlayerJustDodgeHandlerの依存と開始設定を名前付きで組み立てる。
    /// </summary>
    public sealed class Builder {

        /// <summary>
        /// 読み込み時に検証した行動または描画の設定を保持する。
        /// </summary>
        private PlayerJustDodgeSettings? _settings;
        /// <summary>
        /// Scene内の減速Layerを管理する時間サービスを保持する。
        /// </summary>
        private WorldTime? _world;
        /// <summary>
        /// Scene内の画面効果の再生サービスを保持する。
        /// </summary>
        private ScreenEffectController? _screens;
        /// <summary>
        /// 所有者の生存状態を取得する述語を保持する。
        /// </summary>
        private Func<bool>? _isAlive;
        /// <summary>
        /// 成立時に順番に実行する独立した反応の一覧を保持する。
        /// </summary>
        private IReadOnlyList<IJustDodgeReaction>? _reactions;

        /// <summary>
        /// 検証済みAssetの設定を保持する。
        /// </summary>
        internal PlayerJustDodgeSettings Settings => _settings!;
        /// <summary>
        /// Scene内の減速Layerを管理する時間サービスを保持する。
        /// </summary>
        internal WorldTime? World => _world!;
        /// <summary>
        /// Scene内の画面効果の再生サービスを保持する。
        /// </summary>
        internal ScreenEffectController? Screens => _screens!;
        /// <summary>
        /// 所有者の生存状態を取得する述語を保持する。
        /// </summary>
        internal Func<bool> IsAlive => _isAlive!;
        /// <summary>
        /// 成立時に順番に実行する独立した反応の一覧を保持する。
        /// </summary>
        internal IReadOnlyList<IJustDodgeReaction> Reactions => _reactions!;

        /// <summary>
        /// 検証済みAssetの設定を指定する。
        /// </summary>
        /// <param name = "value">検証済みAssetの設定</param>
        /// <returns>このBuilder</returns>
        public Builder WithSettings(PlayerJustDodgeSettings value) {

            _settings = value;
            return this;

        }
        /// <summary>
        /// Scene内の減速Layerを管理する時間サービスを指定する。
        /// </summary>
        /// <param name = "value">Scene内の減速Layerを管理する時間サービス</param>
        /// <returns>このBuilder</returns>
        public Builder WithWorld(WorldTime? value) {

            _world = value;
            return this;

        }
        /// <summary>
        /// Scene内の画面効果の再生サービスを指定する。
        /// </summary>
        /// <param name = "value">Scene内の画面効果の再生サービス</param>
        /// <returns>このBuilder</returns>
        public Builder WithScreens(ScreenEffectController? value) {

            _screens = value;
            return this;

        }
        /// <summary>
        /// 所有者の生存状態を取得する述語を指定する。
        /// </summary>
        /// <param name = "value">所有者の生存状態を取得する述語</param>
        /// <returns>このBuilder</returns>
        public Builder WithIsAlive(Func<bool> value) {

            _isAlive = value;
            return this;

        }
        /// <summary>
        /// 成立時に順番に実行する独立した反応の一覧を指定する。
        /// </summary>
        /// <param name = "value">成立時に順番に実行する独立した反応の一覧</param>
        /// <returns>このBuilder</returns>
        public Builder WithReactions(IReadOnlyList<IJustDodgeReaction> value) {

            _reactions = value;
            return this;

        }
        /// <summary>
        /// 不足項目をまとめて検証し、構築値を固定する。
        /// </summary>
        /// <returns>検証済みのPlayerJustDodgeHandler</returns>
        public PlayerJustDodgeHandler Build() {

            List<string> missing = [];
            if (_settings is null) {

                missing.Add(nameof(Settings));

            }

            if (_isAlive is null) {

                missing.Add(nameof(IsAlive));

            }

            if (_reactions is null) {

                missing.Add(nameof(Reactions));

            }

            if (missing.Count > 0) {

                throw new InvalidOperationException("PlayerJustDodgeHandler.Builder missing: " + string.Join(", ", missing));

            }

            return new PlayerJustDodgeHandler(this);

        }

    }

}
