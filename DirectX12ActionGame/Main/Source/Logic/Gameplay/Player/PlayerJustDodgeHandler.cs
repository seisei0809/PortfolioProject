namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// ジャスト回避の成立を演出の部品と反応の一覧へ配り、解除を行う。
/// </summary>
internal sealed class PlayerJustDodgeHandler {

    /// <summary>
    /// 成立中かどうかと演出の解除を担当する部品を保持する。
    /// </summary>
    private readonly JustDodgeActivity _activity;
    /// <summary>
    /// 成立時に順に適用する反応の一覧を保持する。
    /// </summary>
    private readonly IReadOnlyList<IJustDodgeReaction> _reactions;

    /// <summary>
    /// ジャスト回避の演出が有効かを取得する。
    /// </summary>
    internal bool Active => _activity.Active;

    /// <summary>
    /// 構築済みの演出部品と反応の一覧を受け取る。
    /// </summary>
    /// <param name = "builder">検証済みの構築設定</param>
    private PlayerJustDodgeHandler(Builder builder) {

        _activity = builder.Activity;
        _reactions = builder.Reactions;

    }

    /// <summary>
    /// 空間の展開中は再成立を拒否し、未展開の時だけすべての反応を適用する。
    /// </summary>
    /// <param name = "attacker">回避に成功した攻撃者</param>
    /// <returns>新たに成立した場合はtrue。展開中はfalse</returns>
    internal bool TryTrigger(Character attacker) {

        if (Active) {

            return false;

        }

        foreach (IJustDodgeReaction reaction in _reactions) {

            reaction.Apply(attacker);

        }

        return true;

    }
    /// <summary>
    /// 演出だけを残す反応を適用する。自動回避の表示で使う。
    /// </summary>
    /// <param name = "attacker">回避に関係する攻撃者</param>
    internal void TriggerPresentation(Character attacker) {

        foreach (IJustDodgeReaction reaction in _reactions.Where(reaction => reaction.PresentationOnly)) {

            reaction.Apply(attacker);

        }

    }
    /// <summary>
    /// ウィッチタイムの層と画面効果を解除する。
    /// </summary>
    internal void Reset() => _activity.Reset();

    /// <summary>
    /// PlayerJustDodgeHandlerの必須項目を名前付きで設定し、不足があれば例外にする。
    /// </summary>
    public sealed class Builder {

        /// <summary>
        /// 成立中判定と演出解除を担当する部品を保持する。
        /// </summary>
        private JustDodgeActivity? _activity;
        /// <summary>
        /// 成立時に適用する反応の一覧を保持する。
        /// </summary>
        private IReadOnlyList<IJustDodgeReaction>? _reactions;

        /// <summary>
        /// 検証済みの成立判定と演出解除を取得する。
        /// </summary>
        internal JustDodgeActivity Activity => BuilderValidation.Required(_activity, nameof(Activity));
        /// <summary>
        /// 検証済みの反応一覧を取得する。
        /// </summary>
        internal IReadOnlyList<IJustDodgeReaction> Reactions => BuilderValidation.Required(_reactions, nameof(Reactions));

        /// <summary>
        /// 成立判定と演出解除を担当する部品を指定する。Playerの他の部品と同じ判定を共有するため、呼び出し側で1つだけ作る。
        /// </summary>
        /// <param name = "value">成立判定と演出解除を担当する部品</param>
        /// <returns>このBuilder</returns>
        public Builder WithActivity(JustDodgeActivity value) {

            _activity = value;
            return this;

        }
        /// <summary>
        /// 成立時に適用する反応の一覧を指定する。
        /// </summary>
        /// <param name = "value">成立時に適用する反応の一覧</param>
        /// <returns>このBuilder</returns>
        public Builder WithReactions(IReadOnlyList<IJustDodgeReaction> value) {

            _reactions = value;
            return this;

        }
        /// <summary>
        /// 必須項目を確認し、PlayerJustDodgeHandlerを作成する。
        /// </summary>
        /// <returns>検証済みのPlayerJustDodgeHandler</returns>
        public PlayerJustDodgeHandler Build() {

            List<string> missing = [];
            if (_activity is null) {

                missing.Add(nameof(Activity));

            }

            if (_reactions is null) {

                missing.Add(nameof(Reactions));

            }

            if (missing.Count > 0) {

                throw new InvalidOperationException("PlayerJustDodgeHandler.Builderの必須設定が不足しています: " + string.Join(", ", missing));

            }

            return new PlayerJustDodgeHandler(this);

        }

    }

}
