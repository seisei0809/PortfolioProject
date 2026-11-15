namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// スキルの状態・命中反応・再使用条件を差し替える共通契約。
/// </summary>
internal abstract class PlayerSkill {

    /// <summary>
    /// 所有者の必要な機能を取得する。
    /// </summary>
    protected PlayerSkillContext Context { get; }
    /// <summary>
    /// 使用可能になるまでの進み具合を0から1で取得する。
    /// </summary>
    protected abstract float ChargeRatio { get; }

    /// <summary>
    /// スキルの識別子を取得する。
    /// </summary>
    internal string Id { get; }
    /// <summary>
    /// 空中で使用できるかを取得する。
    /// </summary>
    internal abstract bool AllowInAir { get; }
    /// <summary>
    /// 再使用条件が満たされているかを取得する。
    /// </summary>
    internal abstract bool CanUse { get; }
    /// <summary>
    /// HUDのゲージの割合（0から1）を取得する。使用可能なときだけ1になる。
    /// </summary>
    internal float GaugeRatio => CanUse ? 1.0f : Math.Clamp(ChargeRatio, 0.0f, 0.99f);

    /// <summary>
    /// 識別子と必要な機能を保持する。
    /// </summary>
    /// <param name = "id">登録対象を識別するID</param>
    /// <param name = "context">スキルが使う実行文脈</param>
    protected PlayerSkill(string id, PlayerSkillContext context) {

        Id = id;
        Context = context;

    }

    /// <summary>
    /// 動作に必要な状態を作る。即時発動ならnullを返す。
    /// </summary>
    /// <returns>開始する状態</returns>
    internal abstract IState<PlayerStateLifetime>? CreateActionState();
    /// <summary>
    /// 状態が不要な発動を処理する。
    /// </summary>
    internal virtual void Activate() {

    }
    /// <summary>
    /// 発射済みの部品と再使用待ちを更新する。
    /// </summary>
    /// <param name = "deltaSeconds">このFrameで進める実時間の秒数</param>
    internal abstract void Tick(float deltaSeconds);
    /// <summary>
    /// 状態と見た目を初期化する。
    /// </summary>
    internal abstract void Reset();
    /// <summary>
    /// 区切りの突破時に敵へ残した蓄積・領域を解除する。スキルの使用条件は初期化しない。
    /// </summary>
    internal virtual void EndEncounter() {

    }
    /// <summary>
    /// 演出へ入る時に、敵の位置を止める・引き寄せる領域だけを解除する。蓄積や使用条件は残す。
    /// </summary>
    internal virtual void ReleaseRestraints() {

    }
    /// <summary>
    /// 死亡・無効化・破棄で回避特典の飛行や拘束を解除する。
    /// </summary>
    internal virtual void CancelJustDodgeBonus() {

    }
    /// <summary>
    /// 攻撃の段の命中を受ける。
    /// </summary>
    /// <param name = "target">今回の攻撃またはスキルの相手</param>
    /// <param name = "heavy">強攻撃として扱うか</param>
    /// <param name = "isAttackElement">命中した段がこのスキルの属性か</param>
    internal virtual void OnAttackHit(Character target, bool heavy, bool isAttackElement) {

    }
    /// <summary>
    /// ジャスト回避の成立を受ける。
    /// </summary>
    /// <param name = "attacker">攻撃を発生させたCharacter</param>
    /// <param name = "isCurrentElement">このスキルの属性が現在選択中か</param>
    internal virtual void OnJustDodge(Character attacker, bool isCurrentElement) {

    }
    /// <summary>
    /// 命中対象に対する追加のDamage倍率を取得する。
    /// </summary>
    /// <param name = "target">今回の攻撃またはスキルの相手</param>
    /// <returns>追加倍率</returns>
    internal virtual float DamageMultiplier(Character target) => 1.0f;
    /// <summary>
    /// 対象へ宿った効果の数を取得する。
    /// </summary>
    /// <param name = "target">今回の攻撃またはスキルの相手</param>
    /// <returns>宿った効果の数</returns>
    internal virtual int CountStacks(Character target) => 0;

}
