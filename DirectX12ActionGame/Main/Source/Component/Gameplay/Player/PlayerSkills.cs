namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// スキルの所有と通知の配信だけを担当する。
/// </summary>
internal sealed class PlayerSkills {

    /// <summary>
    /// 独立したスキルの一覧を保持する。
    /// </summary>
    private readonly List<PlayerSkill> _skills;
    /// <summary>
    /// 属性からスキルを引く対応を保持する。
    /// </summary>
    private readonly ElementRegistry _elements;
    /// <summary>
    /// スキルと移動で共有する速度補正を保持する。
    /// </summary>
    private readonly PlayerSpeedModifiers _speeds;

    /// <summary>
    /// 有効な速度上昇が攻撃へ与える倍率を取得する。
    /// </summary>
    internal float AttackSpeedMultiplier => _speeds.Attack;
    /// <summary>
    /// 所有者と解決済みサービスへスキルを接続する。
    /// </summary>
    /// <param name = "context">スキルが使う実行文脈</param>
    /// <param name = "settings">読み込み時に検証した行動または描画の設定</param>
    /// <param name = "elements">属性の選択と通常・強Timelineを同期する管理</param>
    internal PlayerSkills(PlayerSkillContext context, IReadOnlyList<SkillSettings> settings, ElementRegistry elements) {

        _skills = settings.Select(s => SkillFactory.Create(context, s)).ToList();
        _elements = elements;
        _speeds = context.SpeedModifiers;
    }
    /// <summary>
    /// 属性のスキルを取得する。
    /// </summary>
    /// <param name = "element">開始時点の属性設定の取得口</param>
    /// <returns>登録済みスキル</returns>
    internal PlayerSkill Current(string element) => _skills.Single(s => s.Id == _elements.Get(element).SkillId);
    /// <summary>
    /// 全スキルの更新を配る。
    /// </summary>
    /// <param name = "deltaSeconds">このFrameで進める実時間の秒数</param>
    internal void Update(float deltaSeconds) {

        foreach (PlayerSkill skill in _skills) {

            skill.Tick(deltaSeconds);

        }

    }
    /// <summary>
    /// 全スキルへ命中した段を通知する。
    /// </summary>
    /// <param name = "target">今回の攻撃またはスキルの相手</param>
    /// <param name = "element">開始時点の属性設定の取得口</param>
    /// <param name = "heavy">強攻撃として扱うか</param>
    internal void OnAttackHit(Character target, string element, bool heavy) {

        foreach (PlayerSkill skill in _skills) {

            skill.OnAttackHit(target, heavy, skill == Current(element));

        }

    }
    /// <summary>
    /// 全スキルへジャスト回避を通知する。
    /// </summary>
    /// <param name = "attacker">攻撃を発生させたCharacter</param>
    /// <param name = "element">開始時点の属性設定の取得口</param>
    internal void OnJustDodge(Character attacker, string element) {

        foreach (PlayerSkill skill in _skills) {

            skill.OnJustDodge(attacker, skill == Current(element));

        }

    }
    /// <summary>
    /// 全スキルを初期化する。
    /// </summary>
    internal void Reset() {

        foreach (PlayerSkill skill in _skills) {

            skill.Reset();

        }

    }
    /// <summary>
    /// 全スキルへ回避特典の終了を通知する。
    /// </summary>
    internal void CancelJustDodgeBonuses() {

        foreach (PlayerSkill skill in _skills) {

            skill.CancelJustDodgeBonus();

        }

    }
    /// <summary>
    /// 各スキルへ戦闘区間の終了を配る。種類別の後始末はスキル自身へ任せる。
    /// </summary>
    internal void EndEncounter() {

        foreach (PlayerSkill skill in _skills) {

            skill.EndEncounter();

        }

    }
    /// <summary>
    /// 各スキルが対象へ宿している状態の合計を取得する。
    /// </summary>
    /// <param name = "target">今回の攻撃またはスキルの相手</param>
    /// <returns>宿している状態の合計</returns>
    internal int CountStacks(Character target) => _skills.Sum(skill => skill.CountStacks(target));

}
