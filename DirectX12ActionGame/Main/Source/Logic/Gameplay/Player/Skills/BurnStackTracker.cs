using System.Numerics;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// スキルから委譲される独立したBurnStackTrackerの状態と見た目。
/// </summary>
internal sealed class BurnStackTracker {

    /// <summary>
    /// この部品の型付き設定を保持する。
    /// </summary>
    private readonly BurnSkillSettings _settings;
    /// <summary>
    /// スキルを使うPlayerを保持する。
    /// </summary>
    private readonly PlayerSkillContext _owner;
    /// <summary>
    /// 紅炎で敵に宿る炎の見た目を保持する。
    /// </summary>
    private readonly IReadOnlyList<SkillVisual> _burnEmbers;
    /// <summary>
    /// この付与元が炎を宿した対象を保持する。個数の正本は対象自身のデバフ。
    /// </summary>
    private readonly HashSet<Character> _targets = [];
    /// <summary>
    /// 炎が回る角度の経過を保持する。
    /// </summary>
    private float _time;

    /// <summary>
    /// 所有者・設定・解決済みの見た目へ接続する。
    /// </summary>
    /// <param name = "owner">スキルが使う実行文脈</param>
    /// <param name = "settings">読み込み時に検証した行動または描画の設定</param>
    /// <param name = "visuals">配置または解除するVisualの一覧</param>
    internal BurnStackTracker(PlayerSkillContext owner, BurnSkillSettings settings, IReadOnlyList<SkillVisual> visuals) {

        _owner = owner;
        _settings = settings;
        _burnEmbers = visuals;
        SettingsValidation.Require(visuals.Count == 0 || visuals.Count >= settings.MaxStacks, "burn.main",
            "表示プールの個数はmaxStacks以上にしてください。");

    }
    /// <summary>
    /// 指定した敵に宿っている炎の数を取得する。
    /// </summary>
    /// <param name = "target">今回の攻撃またはスキルの相手</param>
    /// <returns>炎の数</returns>
    internal int BurnStacks(Character target) => target.Debuffs.Find<StackingDebuff>(this, _settings.Debuff.Id)?.Stacks ?? 0;
    /// <summary>
    /// 敵に宿った炎をまとめて爆発させる。炎がなければ何もしない。
    /// </summary>
    /// <param name = "target">今回の攻撃またはスキルの相手</param>
    /// <returns>爆発させた場合はtrue</returns>
    internal bool ExplodeBurn(Character? target) {

        if (target is null || !target.IsAlive || BurnStacks(target) <= 0) {

            return false;

        }

        // HP Damageだけを炎の数に比例させ、Breakの基準量は指定した攻撃1回ぶんへ固定する。
        _owner.Combat.Source.Sounds?.Play("skill_heat_start", _owner.Motion.Position);
        BurnSkillSettings burn = _settings;
        int stacks = BurnStacks(target);
        float stagger = stacks >= burn.MaxStacks ? burn.FullStagger : 0.0f;
        target.Debuffs.RemoveSource(this);
        _targets.Remove(target);
        if (target.CanReceiveDamage) {

            float damage = stacks * _settings.DamageFor(BurnDamageKeys.PerStack);
            DamageApplicator.Apply(source: _owner.Combat.Source, target: target, damage: damage, knockback: Vector3.Zero,
                hitStop: burn.HitStop, stagger: stagger, breakScale: BreakScaleFor(damage));

        }

        foreach (TimelineEvent explodeEvent in burn.ExplodeEvents) {

            _owner.Presentation.Dispatch(new TimelineDispatch() { TimelineEvent = explodeEvent, Target = target });

        }

        return true;

    }
    /// <summary>
    /// 炎が宿っている生存中の敵を選ぶ。選択だけを行い、炎は消費しない。
    /// </summary>
    /// <param name = "preferred">優先して命中候補にする対象</param>
    /// <returns>爆発対象の敵。対象がいなければnull</returns>
    internal Character? FindBurnTarget(Character? preferred) {

        if (preferred is { IsAlive: true, IsRuntimeReady: true } && BurnStacks(preferred) > 0) {

            return preferred;

        }

        return _targets.FirstOrDefault(target => target.IsCombatActive && BurnStacks(target) > 0);

    }
    /// <summary>
    /// 敵に炎を宿す。最大数を超えた分は宿らない。
    /// </summary>
    /// <param name = "target">今回の攻撃またはスキルの相手</param>
    /// <param name = "count">取得または生成する個数</param>
    internal void AddBurn(Character target, int count) {

        if (!target.IsCombatActive || count <= 0) {

            return;

        }

        StackingDebuff effect = target.Debuffs.Find<StackingDebuff>(this,
            _settings.Debuff.Id) ?? target.Debuffs.Add(new StackingDebuff(this, _settings.Debuff, _settings.MaxStacks));
        effect.Add(count);
        _owner.Combat.Source.Sounds?.Play("skill_heat_stack", target.AimPoint);
        _targets.Add(target);

    }
    /// <summary>
    /// 経過時間を部品の状態へ反映する。
    /// </summary>
    /// <param name = "deltaSeconds">このFrameで進める実時間の秒数</param>
    internal void Tick(float deltaSeconds) {

        _time += deltaSeconds;
        UpdateBurnEmbers();

    }
    /// <summary>
    /// 状態と見た目を初期化する。
    /// </summary>
    internal void Reset() {

        foreach (Character target in _targets) {

            target.Debuffs.RemoveSource(this);

        }
        _targets.Clear();
        foreach (SkillVisual visual in _burnEmbers) {

            visual.Hide();

        }

    }

    /// <summary>
    /// 合計HP Damageから独立したBreak基準量へ戻す倍率を求める。威力0なら加算しない。
    /// </summary>
    /// <param name="damage">炎の個数を掛けたHP Damage</param>
    /// <returns>既存の命中情報へ渡すBreak倍率</returns>
    private float BreakScaleFor(float damage) => damage > 0.0f ? _owner.Combat.Damage.Attack(_settings.BreakDamageKey).Total / damage : 0.0f;
    /// <summary>
    /// 炎の数に合わせて、宿った敵のまわりに炎を表示する。
    /// </summary>
    private void UpdateBurnEmbers() {

        // 倒れた敵の炎は消す。
        foreach (Character dead in _targets.Where(character => !character.IsCombatActive || BurnStacks(character) == 0).ToArray()) {

            dead.Debuffs.RemoveSource(this);
            _targets.Remove(dead);

        }

        Character? target = _targets.FirstOrDefault();
        int stacks = target is null ? 0 : BurnStacks(target);
        float orbitRadius = _settings.OrbitRadius;
        for (int index = 0; index < _burnEmbers.Count; ++index) {

            SkillVisual ember = _burnEmbers[index];
            if (target is null || index >= stacks) {

                ember.Hide();
                continue;

            }

            // 炎は敵の狙い位置のまわりを、数に応じて等間隔に回る。
            float angle = _time * _settings.OrbitSpeed + index * MathF.PI * 2.0f / Math.Max(stacks, 1);
            Vector3 offset = new(MathF.Cos(angle) * orbitRadius,
                MathF.Sin(angle * 2.0f) * _settings.OrbitVerticalAmplitude, MathF.Sin(angle) * orbitRadius);
            Vector3 position = target.AimPoint + offset;
            if (ember.IsShown) {

                ember.MoveTo(position);

            }
            else {

                ember.Show(position);

            }

        }

    }

}
