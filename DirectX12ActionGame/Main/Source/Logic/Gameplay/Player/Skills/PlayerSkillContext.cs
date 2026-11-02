namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// スキルが使う移動・戦闘・行動生成・表示を、用途別の部品として接続する。
/// </summary>
internal sealed class PlayerSkillContext {

    /// <summary>
    /// 所有者の移動と速度補正の窓口を取得する。
    /// </summary>
    internal PlayerMotion Motion { get; }
    /// <summary>
    /// 命中元・対象・射程・威力の窓口を取得する。
    /// </summary>
    internal SkillCombat Combat { get; }
    /// <summary>
    /// 行動生成と空中状態の読取口を取得する。
    /// </summary>
    internal SkillActions Actions { get; }
    /// <summary>
    /// イベントと演出の送り先を取得する。
    /// </summary>
    internal SkillPresentation Presentation { get; }

    /// <summary>
    /// 構築側で完成した用途別の部品を受け取る。
    /// </summary>
    /// <param name="builder">必要な部品を検証済みの構築設定</param>
    private PlayerSkillContext(Builder builder) {

        Motion = builder.Motion;
        Combat = builder.Combat;
        Actions = builder.Actions;
        Presentation = builder.Presentation;

    }
    /// <summary>
    /// 用途ごとの部品を接続し、未接続なら構築を拒否する。
    /// </summary>
    internal sealed class Builder {

        /// <summary>
        /// 接続する移動部品を保持する。
        /// </summary>
        private PlayerMotion? _motion;
        /// <summary>
        /// 接続する戦闘部品を保持する。
        /// </summary>
        private SkillCombat? _combat;
        /// <summary>
        /// 接続する行動生成を保持する。
        /// </summary>
        private SkillActions? _actions;
        /// <summary>
        /// 接続する表示部品を保持する。
        /// </summary>
        private SkillPresentation? _presentation;

        /// <summary>
        /// 接続済みの移動部品を取得する。
        /// </summary>
        internal PlayerMotion Motion => BuilderValidation.Required(_motion, nameof(Motion));
        /// <summary>
        /// 接続済みの戦闘部品を取得する。
        /// </summary>
        internal SkillCombat Combat => BuilderValidation.Required(_combat, nameof(Combat));
        /// <summary>
        /// 接続済みの行動生成を取得する。
        /// </summary>
        internal SkillActions Actions => BuilderValidation.Required(_actions, nameof(Actions));
        /// <summary>
        /// 接続済みの表示部品を取得する。
        /// </summary>
        internal SkillPresentation Presentation => BuilderValidation.Required(_presentation, nameof(Presentation));

        /// <summary>
        /// 移動部品を接続する。
        /// </summary>
        /// <param name="value">構築済みの移動部品</param>
        /// <returns>このBuilder</returns>
        internal Builder WithMotion(PlayerMotion value) {

            _motion = value;
            return this;

        }
        /// <summary>
        /// 戦闘部品を接続する。
        /// </summary>
        /// <param name="value">構築済みの戦闘部品</param>
        /// <returns>このBuilder</returns>
        internal Builder WithCombat(SkillCombat value) {

            _combat = value;
            return this;

        }
        /// <summary>
        /// 行動生成を接続する。
        /// </summary>
        /// <param name="value">構築済みの行動生成</param>
        /// <returns>このBuilder</returns>
        internal Builder WithActions(SkillActions value) {

            _actions = value;
            return this;

        }
        /// <summary>
        /// 表示部品を接続する。
        /// </summary>
        /// <param name="value">構築済みの表示部品</param>
        /// <returns>このBuilder</returns>
        internal Builder WithPresentation(SkillPresentation value) {

            _presentation = value;
            return this;

        }
        /// <summary>
        /// 必須の用途別部品を検証して、接続情報を固定する。
        /// </summary>
        /// <returns>完成したスキル用の接続情報</returns>
        internal PlayerSkillContext Build() => new(this);

    }

}
