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
    /// 使用可能通知の音を鳴らす所有者を保持する。
    /// </summary>
    private readonly Character _owner;
    /// <summary>
    /// 使用可能への変化を監視する、現在選択中のスキルを保持する。
    /// </summary>
    private PlayerSkill? _observedSkill;
    /// <summary>
    /// 選択中のスキルが前回使用可能だったかを保持する。
    /// </summary>
    private bool _wasReady;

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
        _speeds = context.Motion.SpeedModifiers;
        _owner = context.Combat.Source;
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
    /// <param name="element">現在選択中の属性</param>
    /// <param name="announce">使用可能になった音を鳴らしてよいか。演出で操作を止めている間はfalseにし、操作が戻った時に鳴らす</param>
    internal void Update(float deltaSeconds, string element, bool announce) {

        PlayerSkill selected = Current(element);
        // 新しい選択の初期状態は通知せず、以後の使用可能への変化を追う。
        ObserveReadiness(selected, announce);

        foreach (PlayerSkill skill in _skills) {

            skill.Tick(deltaSeconds);

        }
        ObserveReadiness(selected, announce);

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
        if (_observedSkill is { } selected) {

            ObserveReadiness(selected);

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
        if (_observedSkill is { } selected) {

            ObserveReadiness(selected);

        }

    }
    /// <summary>
    /// 全スキルを初期化する。
    /// </summary>
    internal void Reset() {

        foreach (PlayerSkill skill in _skills) {

            skill.Reset();

        }
        _observedSkill = null;
        _wasReady = false;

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
    /// 各スキルへ、敵の拘束だけを解くよう配る。蓄積は残す。
    /// </summary>
    internal void ReleaseRestraints() {

        foreach (PlayerSkill skill in _skills) {

            skill.ReleaseRestraints();

        }

    }
    /// <summary>
    /// 各スキルが対象へ宿している状態の合計を取得する。
    /// </summary>
    /// <param name = "target">今回の攻撃またはスキルの相手</param>
    /// <returns>宿している状態の合計</returns>
    internal int CountStacks(Character target) => _skills.Sum(skill => skill.CountStacks(target));
    /// <summary>
    /// 選択中のスキルが使用可能になった瞬間だけ、共通の通知音を鳴らす。
    /// </summary>
    /// <param name="skill">使用可否を確認するスキル</param>
    /// <param name="announce">音を鳴らしてよいか。falseの間は前の状態を保ち、鳴らせるようになった時に変化を通知する</param>
    private void ObserveReadiness(PlayerSkill skill, bool announce = true) {

        if (!announce && ReferenceEquals(_observedSkill, skill)) {

            return;

        }
        bool ready = skill.CanUse;
        if (ReferenceEquals(_observedSkill, skill) && !_wasReady && ready && _owner.IsCombatActive) {

            _owner.Sounds?.Play("skill_ready");

        }
        _observedSkill = skill;
        _wasReady = ready;

    }

}
