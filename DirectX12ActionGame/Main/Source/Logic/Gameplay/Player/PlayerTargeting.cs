using System.Numerics;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// Lock-onと近い敵の選択だけを行動へ公開する。
/// </summary>
internal sealed class PlayerTargeting {

    /// <summary>
    /// 自分の位置の取得元を保持する。
    /// </summary>
    private readonly PlayerMotion _motion;
    /// <summary>
    /// 陣営の取得元を保持する。
    /// </summary>
    private readonly ICombatant _actor;
    /// <summary>
    /// Lock-onを保持する。
    /// </summary>
    private readonly PlayerLockOn _lockOn;
    /// <summary>
    /// このSceneの相手の一覧を保持する。
    /// </summary>
    private readonly CombatRegistry _registry;

    /// <summary>
    /// Lock-on対象を取得する。
    /// </summary>
    public LockOnTarget? LockOnTarget => _lockOn.Target;

    /// <summary>
    /// 検証済みBuilderの値を、このPlayerTargetingへ固定する。
    /// </summary>
    /// <param name = "builder">必須項目を確認した構築設定</param>
    private PlayerTargeting(Builder builder) {

        PlayerMotion motion = builder.Motion;
        ICombatant actor = builder.Actor;
        PlayerLockOn lockOn = builder.LockOn;
        CombatRegistry registry = builder.Registry;
        _motion = motion;
        _actor = actor;
        _lockOn = lockOn;
        _registry = registry;

    }

    /// <summary>
    /// 被弾形状までの3次元距離が最も近い生きた敵を選択する。通常攻撃の妖精と同じ測り方をする。
    /// </summary>
    /// <param name = "range">選択距離</param>
    /// <returns>対象。範囲外ならnull</returns>
    public Character? FindNearestEnemy(float range) {

        Character? nearest = null;
        float best = range;
        foreach (Character character in _registry.Characters) {

            if (character.Team == _actor.Team || !character.IsAlive || !character.IsRuntimeReady) {

                continue;

            }

            float distance = character.DistanceToHurtShape(_motion.AimPoint);
            if (distance <= best) {

                best = distance;
                nearest = character;

            }

        }

        return nearest;

    }
    /// <summary>
    /// Lock-onを解除する。
    /// </summary>
    public void Clear() => _lockOn.Clear();
    /// <summary>
    /// PlayerTargetingの依存と開始設定を名前付きで組み立てる。
    /// </summary>
    public sealed class Builder {

        /// <summary>
        /// World位置・Yaw・速度を扱う移動契約を保持する。
        /// </summary>
        private PlayerMotion? _motion;
        /// <summary>
        /// 構築に必要なActorを保持する。
        /// </summary>
        private ICombatant? _actor;
        /// <summary>
        /// 現在のLock-on相手を保持する照準管理を保持する。
        /// </summary>
        private PlayerLockOn? _lockOn;
        /// <summary>
        /// Scene内の戦闘対象を登録する一覧を保持する。
        /// </summary>
        private CombatRegistry? _registry;

        /// <summary>
        /// 位置・向き・速度を扱う移動契約を保持する。
        /// </summary>
        internal PlayerMotion Motion => BuilderValidation.Required(_motion, nameof(Motion));
        /// <summary>
        /// 行動と描画の基準となる所有者を保持する。
        /// </summary>
        internal ICombatant Actor => BuilderValidation.Required(_actor, nameof(Actor));
        /// <summary>
        /// 現在のLock-on相手を保持する照準管理を保持する。
        /// </summary>
        internal PlayerLockOn LockOn => BuilderValidation.Required(_lockOn, nameof(LockOn));
        /// <summary>
        /// Scene内の戦闘対象を登録する一覧を保持する。
        /// </summary>
        internal CombatRegistry Registry => BuilderValidation.Required(_registry, nameof(Registry));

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
        /// 行動と描画の基準となる所有者を指定する。
        /// </summary>
        /// <param name = "value">行動と描画の基準となる所有者</param>
        /// <returns>このBuilder</returns>
        public Builder WithActor(ICombatant value) {

            _actor = value;
            return this;

        }
        /// <summary>
        /// 現在のLock-on相手を保持する照準管理を指定する。
        /// </summary>
        /// <param name = "value">現在のLock-on相手を保持する照準管理</param>
        /// <returns>このBuilder</returns>
        public Builder WithLockOn(PlayerLockOn value) {

            _lockOn = value;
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
        /// 不足項目をまとめて検証し、構築値を固定する。
        /// </summary>
        /// <returns>検証済みのPlayerTargeting</returns>
        public PlayerTargeting Build() {

            List<string> missing = [];
            if (_motion is null) {

                missing.Add(nameof(Motion));

            }

            if (_actor is null) {

                missing.Add(nameof(Actor));

            }

            if (_lockOn is null) {

                missing.Add(nameof(LockOn));

            }

            if (_registry is null) {

                missing.Add(nameof(Registry));

            }

            if (missing.Count > 0) {

                throw new InvalidOperationException("PlayerTargeting.Builderの必須設定が不足しています: " + string.Join(", ", missing));

            }

            return new PlayerTargeting(this);

        }

    }

}

