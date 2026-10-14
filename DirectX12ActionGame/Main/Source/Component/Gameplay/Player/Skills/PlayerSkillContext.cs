using System.Numerics;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// Playerの機能を狭いスキル用の契約へ橋渡しする。
/// </summary>
internal sealed class PlayerSkillContext {

    /// <summary>
    /// 所有者を保持する。
    /// </summary>
    private readonly PlayerMotion _motion;
    /// <summary>
    /// Target選択の窓口を保持する。
    /// </summary>
    private readonly PlayerTargeting _targeting;
    /// <summary>
    /// Sceneの戦闘対象を保持する。
    /// </summary>
    private readonly CombatRegistry _registry;
    /// <summary>
    /// イベント送り先を保持する。
    /// </summary>
    private readonly TimelineEventDispatcher _events;

    /// <summary>
    /// DamageSourceを取得する。
    /// </summary>
    public Character DamageSource { get; }
    /// <summary>
    /// Positionを取得する。
    /// </summary>
    public Vector3 Position => _motion.Position;
    /// <summary>
    /// Forwardを取得する。
    /// </summary>
    public Vector3 Forward => _motion.Forward;
    /// <summary>
    /// AimPointを取得する。
    /// </summary>
    public Vector3 AimPoint => _motion.AimPoint;
    /// <summary>
    /// Teamを取得する。
    /// </summary>
    public int Team => DamageSource.Team;
    /// <summary>
    /// Motorを取得する。
    /// </summary>
    public CharacterMotor Motor => _motion.Motor;
    /// <summary>
    /// Damageを取得する。
    /// </summary>
    public PlayerDamageSettings Damage { get; }
    /// <summary>
    /// LockOnTargetを取得する。
    /// </summary>
    public LockOnTarget? LockOnTarget => _targeting.LockOnTarget;
    /// <summary>
    /// Combatantsを取得する。
    /// </summary>
    public IEnumerable<Character> Combatants => _registry.Characters;
    /// <summary>
    /// 演出サービスを取得する。
    /// </summary>
    public EffectSpawner? Effects { get; }
    /// <summary>
    /// 見た目の解決役を取得する。
    /// </summary>
    public SkillVisualResolver Visuals { get; }
    /// <summary>
    /// State生成元を取得する。
    /// </summary>
    public PlayerStateFactory States { get; }
    /// <summary>
    /// 空中状態を取得する。
    /// </summary>
    public PlayerAirborne Air { get; }

    /// <summary>
    /// 実行時情報を作り直さずTimelineの登録Handlerへ渡す。
    /// </summary>
    /// <param name = "request">イベントと発火時の情報</param>
    public void Dispatch(TimelineDispatch request) => _events.Dispatch(request);
    /// <summary>
    /// 指定位置にEffectを出す。
    /// </summary>
    /// <param name = "effect">再生するParticle AssetのPath</param>
    /// <param name = "position">World空間の発生位置</param>
    public void SpawnEffect(string effect, Vector3 position) => Effects?.Spawn(effect: effect, position: position, scale: 1, timeScale: 1, owner: DamageSource);

    /// <summary>
    /// 検証済みBuilderの値を、このPlayerSkillContextへ固定する。
    /// </summary>
    /// <param name = "builder">必須項目を確認した構築設定</param>
    private PlayerSkillContext(Builder builder) {

        Character source = builder.Source;
        PlayerMotion motion = builder.Motion;
        PlayerTargeting targeting = builder.Targeting;
        CombatRegistry registry = builder.Registry;
        TimelineEventDispatcher events = builder.Events;
        PlayerDamageSettings damage = builder.Damage;
        PlayerStateFactory states = builder.States;
        PlayerAirborne air = builder.Air;
        SkillVisualResolver visuals = builder.Visuals;
        EffectSpawner? effects = builder.Effects;
        DamageSource = source;
        _motion = motion;
        _targeting = targeting;
        _registry = registry;
        _events = events;
        Damage = damage;
        States = states;
        Air = air;
        Visuals = visuals;
        Effects = effects;

    }

    /// <summary>
    /// PlayerSkillContextの依存と開始設定を名前付きで組み立てる。
    /// </summary>
    public sealed class Builder {

        /// <summary>
        /// 命中情報または描画Poseの取得元を保持する。
        /// </summary>
        private Character? _source;
        /// <summary>
        /// World位置・Yaw・速度を扱う移動契約を保持する。
        /// </summary>
        private PlayerMotion? _motion;
        /// <summary>
        /// 射程内の相手とLock-onを解決する照準契約を保持する。
        /// </summary>
        private PlayerTargeting? _targeting;
        /// <summary>
        /// Scene内の戦闘対象を登録する一覧を保持する。
        /// </summary>
        private CombatRegistry? _registry;
        /// <summary>
        /// 検証するTimelineイベントの一覧を保持する。
        /// </summary>
        private TimelineEventDispatcher? _events;
        /// <summary>
        /// Profileに置いた共通Damageの参照表を保持する。
        /// </summary>
        private PlayerDamageSettings? _damage;
        /// <summary>
        /// 型付きBuilderからStateを生成するFactoryを保持する。
        /// </summary>
        private PlayerStateFactory? _states;
        /// <summary>
        /// ジャンプ回数と空中行動の取得口を保持する。
        /// </summary>
        private PlayerAirborne? _air;
        /// <summary>
        /// 配置または解除するVisualの一覧を保持する。
        /// </summary>
        private SkillVisualResolver? _visuals;
        /// <summary>
        /// 構築に必要なEffectsを保持する。
        /// </summary>
        private EffectSpawner? _effects;

        /// <summary>
        /// 行動と描画の基準となる所有者を保持する。
        /// </summary>
        internal Character Source => _source!;
        /// <summary>
        /// 位置・向き・速度を扱う移動契約を保持する。
        /// </summary>
        internal PlayerMotion Motion => _motion!;
        /// <summary>
        /// 射程内の相手とLock-onを解決する照準契約を保持する。
        /// </summary>
        internal PlayerTargeting Targeting => _targeting!;
        /// <summary>
        /// Scene内の戦闘対象を登録する一覧を保持する。
        /// </summary>
        internal CombatRegistry Registry => _registry!;
        /// <summary>
        /// Timelineイベントを登録Handlerへ配信する実行口を保持する。
        /// </summary>
        internal TimelineEventDispatcher Events => _events!;
        /// <summary>
        /// Profileに置いた共通Damageの参照表を保持する。
        /// </summary>
        internal PlayerDamageSettings Damage => _damage!;
        /// <summary>
        /// 狭い契約からStateを生成するFactoryを保持する。
        /// </summary>
        internal PlayerStateFactory States => _states!;
        /// <summary>
        /// ジャンプ回数と空中行動の取得口を保持する。
        /// </summary>
        internal PlayerAirborne Air => _air!;
        /// <summary>
        /// Visualsとして使用する構築値を保持する。
        /// </summary>
        internal SkillVisualResolver Visuals => _visuals!;
        /// <summary>
        /// Particleを発生させる送り先を保持する。
        /// </summary>
        internal EffectSpawner? Effects => _effects!;

        /// <summary>
        /// 行動と描画の基準となる所有者を指定する。
        /// </summary>
        /// <param name = "value">行動と描画の基準となる所有者</param>
        /// <returns>このBuilder</returns>
        public Builder WithSource(Character value) {

            _source = value;
            return this;

        }
        /// <summary>
        /// 位置・向き・速度を扱う移動契約を指定する。
        /// </summary>
        /// <param name = "value">位置・向き・速度を扱う移動契約</param>
        /// <returns>このBuilder</returns>
        public Builder WithMotion(PlayerMotion value) {

            _motion = value;
            return this;

        }
        /// <summary>
        /// 射程内の相手とLock-onを解決する照準契約を指定する。
        /// </summary>
        /// <param name = "value">射程内の相手とLock-onを解決する照準契約</param>
        /// <returns>このBuilder</returns>
        public Builder WithTargeting(PlayerTargeting value) {

            _targeting = value;
            return this;

        }
        /// <summary>
        /// Scene内の戦闘対象を登録する一覧を指定する。
        /// </summary>
        /// <param name = "value">Scene内の戦闘対象を登録する一覧</param>
        /// <returns>このBuilder</returns>
        public Builder WithRegistry(CombatRegistry value) {

            _registry = value;
            return this;

        }
        /// <summary>
        /// Timelineイベントを登録Handlerへ配信する実行口を指定する。
        /// </summary>
        /// <param name = "value">Timelineイベントを登録Handlerへ配信する実行口</param>
        /// <returns>このBuilder</returns>
        public Builder WithEvents(TimelineEventDispatcher value) {

            _events = value;
            return this;

        }
        /// <summary>
        /// Profileに置いた共通Damageの参照表を指定する。
        /// </summary>
        /// <param name = "value">Profileに置いた共通Damageの参照表</param>
        /// <returns>このBuilder</returns>
        public Builder WithDamage(PlayerDamageSettings value) {

            _damage = value;
            return this;

        }
        /// <summary>
        /// 狭い契約からStateを生成するFactoryを指定する。
        /// </summary>
        /// <param name = "value">狭い契約からStateを生成するFactory</param>
        /// <returns>このBuilder</returns>
        public Builder WithStates(PlayerStateFactory value) {

            _states = value;
            return this;

        }
        /// <summary>
        /// ジャンプ回数と空中行動の取得口を指定する。
        /// </summary>
        /// <param name = "value">ジャンプ回数と空中行動の取得口</param>
        /// <returns>このBuilder</returns>
        public Builder WithAir(PlayerAirborne value) {

            _air = value;
            return this;

        }
        /// <summary>
        /// Visualsとして使用する構築値を指定する。
        /// </summary>
        /// <param name = "value">Visualsとして使用する構築値</param>
        /// <returns>このBuilder</returns>
        public Builder WithVisuals(SkillVisualResolver value) {

            _visuals = value;
            return this;

        }
        /// <summary>
        /// Particleを発生させる送り先を指定する。
        /// </summary>
        /// <param name = "value">Particleを発生させる送り先</param>
        /// <returns>このBuilder</returns>
        public Builder WithEffects(EffectSpawner? value) {

            _effects = value;
            return this;

        }
        /// <summary>
        /// 不足項目をまとめて検証し、構築値を固定する。
        /// </summary>
        /// <returns>検証済みのPlayerSkillContext</returns>
        public PlayerSkillContext Build() {

            List<string> missing = [];
            if (_source is null) {

                missing.Add(nameof(Source));

            }

            if (_motion is null) {

                missing.Add(nameof(Motion));

            }

            if (_targeting is null) {

                missing.Add(nameof(Targeting));

            }

            if (_registry is null) {

                missing.Add(nameof(Registry));

            }

            if (_events is null) {

                missing.Add(nameof(Events));

            }

            if (_damage is null) {

                missing.Add(nameof(Damage));

            }

            if (_states is null) {

                missing.Add(nameof(States));

            }

            if (_air is null) {

                missing.Add(nameof(Air));

            }

            if (_visuals is null) {

                missing.Add(nameof(Visuals));

            }

            if (missing.Count > 0) {

                throw new InvalidOperationException("PlayerSkillContext.Builder missing: " + string.Join(", ", missing));

            }

            return new PlayerSkillContext(this);

        }

    }

}
