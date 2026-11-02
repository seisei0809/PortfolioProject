namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 属性ごとのTimelineを読み、属性変更の通知と妖精・スタミナの同期を担当する。
/// </summary>
internal sealed class PlayerElementController {

    /// <summary>
    /// 順序つき属性の定義を保持する。
    /// </summary>
    private readonly ElementRegistry _definitions;
    /// <summary>
    /// 属性ごとの通常攻撃を保持する。
    /// </summary>
    private readonly Dictionary<string, ActionTimeline[]> _normal = [];
    /// <summary>
    /// 属性ごとの強攻撃を保持する。
    /// </summary>
    private readonly Dictionary<string, ActionTimeline[]> _heavy = [];
    /// <summary>
    /// 妖精の表示を保持する。
    /// </summary>
    private readonly FairyCompanion[] _fairies;
    /// <summary>
    /// 属性の最大スタミナを同期する部品を保持する。
    /// </summary>
    private readonly PlayerStamina _stamina;

    /// <summary>
    /// 現在の属性定義を取得する。
    /// </summary>
    internal ElementDefinition Current { get; private set; }
    /// <summary>
    /// 現在の通常Timelineを取得する。
    /// </summary>
    internal ActionTimeline[] Normal => _normal[Current.Id];
    /// <summary>
    /// 現在の強Timelineを取得する。
    /// </summary>
    internal ActionTimeline[] Heavy => _heavy[Current.Id];

    /// <summary>
    /// 検証済みBuilderの値を、このPlayerElementControllerへ固定する。
    /// </summary>
    /// <param name = "builder">必須項目を確認した構築設定</param>
    private PlayerElementController(Builder builder) {

        PlayerProfile profile = builder.Profile;
        Func<string, ActionTimeline> load = builder.Load;
        FairyCompanion[] fairies = builder.Fairies;
        PlayerStamina stamina = builder.Stamina;
        _definitions = profile.Elements;
        _fairies = fairies;
        _stamina = stamina;
        Current = _definitions.Get(profile.StartElement);
        foreach (ElementDefinition element in _definitions) {

            _normal.Add(element.Id, profile.ComboFor(element.Id).Select(load).ToArray());
            _heavy.Add(element.Id, profile.HeavyComboFor(element.Id).Select(load).ToArray());

        }

        Set(profile.StartElement);

    }

    /// <summary>
    /// 現在の属性を更新し、表示と最大スタミナを同期する。
    /// </summary>
    /// <param name = "id">登録対象を識別するID</param>
    internal void Set(string id) {

        Current = _definitions.Get(id);
        foreach (FairyCompanion fairy in _fairies) {

            fairy.SetEffect(Current.FairyEffect);

        }

        _stamina.SetMaximum(Current.Stamina);

    }

    /// <summary>
    /// PlayerElementControllerの依存と開始設定を名前付きで組み立てる。
    /// </summary>
    public sealed class Builder {

        /// <summary>
        /// 検証済みPlayer Profileを保持する。
        /// </summary>
        private PlayerProfile? _profile;
        /// <summary>
        /// Profile参照を検証してTimelineを読み込む関数を保持する。
        /// </summary>
        private Func<string, ActionTimeline>? _load;
        /// <summary>
        /// このPlayerを所有者とする妖精の一覧を保持する。
        /// </summary>
        private FairyCompanion[]? _fairies;
        /// <summary>
        /// 属性別の最大値と回避消費を管理するスタミナを保持する。
        /// </summary>
        private PlayerStamina? _stamina;

        /// <summary>
        /// 検証済みAssetの設定を保持する。
        /// </summary>
        internal PlayerProfile Profile => BuilderValidation.Required(_profile, nameof(Profile));
        /// <summary>
        /// Profile参照を検証してTimelineを読み込む関数を保持する。
        /// </summary>
        internal Func<string, ActionTimeline> Load => BuilderValidation.Required(_load, nameof(Load));
        /// <summary>
        /// このPlayerを所有者とする妖精の一覧を保持する。
        /// </summary>
        internal FairyCompanion[] Fairies => BuilderValidation.Required(_fairies, nameof(Fairies));
        /// <summary>
        /// 属性別の最大値と回避消費を管理するスタミナを保持する。
        /// </summary>
        internal PlayerStamina Stamina => BuilderValidation.Required(_stamina, nameof(Stamina));

        /// <summary>
        /// 検証済みAssetの設定を指定する。
        /// </summary>
        /// <param name = "value">検証済みAssetの設定</param>
        /// <returns>このBuilder</returns>
        public Builder WithProfile(PlayerProfile value) {

            _profile = value;
            return this;

        }
        /// <summary>
        /// Profile参照を検証してTimelineを読み込む関数を指定する。
        /// </summary>
        /// <param name = "value">Profile参照を検証してTimelineを読み込む関数</param>
        /// <returns>このBuilder</returns>
        public Builder WithLoad(Func<string, ActionTimeline> value) {

            _load = value;
            return this;

        }
        /// <summary>
        /// このPlayerを所有者とする妖精の一覧を指定する。
        /// </summary>
        /// <param name = "value">このPlayerを所有者とする妖精の一覧</param>
        /// <returns>このBuilder</returns>
        public Builder WithFairies(FairyCompanion[] value) {

            _fairies = value;
            return this;

        }
        /// <summary>
        /// 属性別の最大値と回避消費を管理するスタミナを指定する。
        /// </summary>
        /// <param name = "value">属性別の最大値と回避消費を管理するスタミナ</param>
        /// <returns>このBuilder</returns>
        public Builder WithStamina(PlayerStamina value) {

            _stamina = value;
            return this;

        }
        /// <summary>
        /// 不足項目をまとめて検証し、構築値を固定する。
        /// </summary>
        /// <returns>検証済みのPlayerElementController</returns>
        public PlayerElementController Build() {

            List<string> missing = [];
            if (_profile is null) {

                missing.Add(nameof(Profile));

            }

            if (_load is null) {

                missing.Add(nameof(Load));

            }

            if (_fairies is null) {

                missing.Add(nameof(Fairies));

            }

            if (_stamina is null) {

                missing.Add(nameof(Stamina));

            }

            if (missing.Count > 0) {

                throw new InvalidOperationException("PlayerElementController.Builderの必須設定が不足しています: " + string.Join(", ", missing));

            }

            return new PlayerElementController(this);

        }

    }

}
