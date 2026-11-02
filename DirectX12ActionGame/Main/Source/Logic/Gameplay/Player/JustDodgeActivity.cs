using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 世界と画面の一致した有効期間を判定し、反応の送り先と分離する。
/// </summary>
internal sealed class JustDodgeActivity {

    /// <summary>
    /// 減速Layerと画面効果の識別設定を保持する。
    /// </summary>
    private readonly PlayerJustDodgeSettings _settings;
    /// <summary>
    /// Sceneの減速Layerを問い合わせる取得口を保持する。
    /// </summary>
    private readonly WorldTime? _world;
    /// <summary>
    /// Sceneの画面効果を問い合わせる取得口を保持する。
    /// </summary>
    private readonly ScreenEffectController? _screens;
    /// <summary>
    /// 所有者が生存しているかの取得口を保持する。
    /// </summary>
    private readonly Func<bool> _isAlive;

    /// <summary>
    /// 設定した世界と画面が同時に有効かを取得する。
    /// </summary>
    internal bool Active => _isAlive() && _world?.IsActive(_settings.WitchTime.Layer) == true && _screens?.IsPlayingPath(_settings.ScreenEffect) == true && _screens.Enabled && _screens.GameObject.Active;

    /// <summary>
    /// 完成した設定をコピーし、初期化待ちの参照を作らない。
    /// </summary>
    /// <param name = "builder">検証済みの環境設定</param>
    private JustDodgeActivity(Builder builder) {

        _settings = BuilderValidation.Required(builder.Settings, nameof(builder.Settings));
        _world = builder.World;
        _screens = builder.Screens;
        _isAlive = BuilderValidation.Required(builder.IsAlive, nameof(builder.IsAlive));

    }

    /// <summary>
    /// ウィッチタイムの層と画面効果を解除する。
    /// </summary>
    internal void Reset() {

        _world?.Release(_settings.WitchTime.Layer);
        _screens?.Stop(_settings.ScreenEffect);

    }
    /// <summary>
    /// 有効期間の判定に必要な環境だけを構築する。
    /// </summary>
    internal sealed class Builder {

        /// <summary>
        /// 検証済みのジャスト回避設定を保持する。
        /// </summary>
        internal PlayerJustDodgeSettings? Settings { get; private set; }
        /// <summary>
        /// Scene内の時間管理を保持する。
        /// </summary>
        internal WorldTime? World { get; private set; }
        /// <summary>
        /// Scene内の画面効果管理を保持する。
        /// </summary>
        internal ScreenEffectController? Screens { get; private set; }
        /// <summary>
        /// 所有者の生存状態を問い合わせる述語を保持する。
        /// </summary>
        internal Func<bool>? IsAlive { get; private set; }

        /// <summary>
        /// 判定に使う設定を指定する。
        /// </summary>
        /// <param name = "value">検証済みのProfile設定</param>
        /// <returns>このBuilder</returns>
        internal Builder WithSettings(PlayerJustDodgeSettings value) {

            Settings = value;
            return this;

        }
        /// <summary>
        /// Sceneの時間管理を指定する。
        /// </summary>
        /// <param name = "value">時間管理。未配置なら効果は非Active</param>
        /// <returns>このBuilder</returns>
        internal Builder WithWorld(WorldTime? value) {

            World = value;
            return this;

        }
        /// <summary>
        /// Sceneの画面効果管理を指定する。
        /// </summary>
        /// <param name = "value">画面効果。未配置なら効果は非Active</param>
        /// <returns>このBuilder</returns>
        internal Builder WithScreens(ScreenEffectController? value) {

            Screens = value;
            return this;

        }
        /// <summary>
        /// 所有者の生存状態を指定する。
        /// </summary>
        /// <param name = "value">生存状態の取得口</param>
        /// <returns>このBuilder</returns>
        internal Builder WithIsAlive(Func<bool> value) {

            IsAlive = value;
            return this;

        }
        /// <summary>
        /// 必須項目をまとめて検証し、有効期間の判定部品を返す。
        /// </summary>
        /// <returns>変更不能な環境を持つ判定部品</returns>
        internal JustDodgeActivity Build() {

            List<string> missing = [];
            if (Settings is null) {

                missing.Add(nameof(Settings));

            }

            if (IsAlive is null) {

                missing.Add(nameof(IsAlive));

            }

            if (missing.Count > 0) {

                throw new InvalidOperationException("JustDodgeActivity.Builderの必須設定が不足しています: " + string.Join(", ", missing));

            }

            return new JustDodgeActivity(this);

        }

    }

}
