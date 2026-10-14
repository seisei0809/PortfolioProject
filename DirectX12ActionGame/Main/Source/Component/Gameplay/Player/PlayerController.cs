using System.Numerics;
using Seisei3DActionGame.Framework;
using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// Sceneの入力参照とCharacter LifecycleをPlayer Runtimeへ接続する。
/// </summary>
[SceneComponent("PlayerController")]
public sealed class PlayerController : Character {

    /// <summary>
    /// 移動入力のCamera基準を保持する。
    /// </summary>
    [SerializeField]
    private GameObject? movementReference = null;
    /// <summary>
    /// Effectの送り先を保持する。
    /// </summary>
    [SerializeField]
    private GameObject? effects = null;

    /// <summary>
    /// このCharacterが所有する行動と表示の生存期間を保持する。
    /// </summary>
    private PlayerRuntime? _runtime;
    /// <summary>
    /// 読み込んだProfileを保持する。
    /// </summary>
    private PlayerProfile _profile = new();

    /// <summary>
    /// Lock-on対象を取得する。
    /// </summary>
    public LockOnTarget? LockOnTarget => _runtime?.Status.LockOnTarget;
    /// <summary>
    /// ジャスト回避の成立表示の残り時間を取得する。
    /// </summary>
    public float JustDodgeDisplayRemaining => _runtime?.JustDodgeDisplayRemaining ?? 0;
    /// <summary>
    /// 現在の属性IDを取得する。
    /// </summary>
    public string Element => _runtime?.Element ?? _profile.StartElement;
    /// <summary>
    /// スタミナを取得する。
    /// </summary>
    public float StaminaCurrent => _runtime?.Status.Snapshot.StaminaCurrent ?? 0;
    /// <summary>
    /// スタミナの最大値を取得する。
    /// </summary>
    public float StaminaMaximum => _runtime?.Status.Snapshot.StaminaMaximum ?? 1;
    /// <summary>
    /// スキル表示を取得する。
    /// </summary>
    public string SkillStatus => _runtime?.Status.Snapshot.SkillStatus ?? string.Empty;
    /// <summary>
    /// 現在の行動表示を取得する。
    /// </summary>
    public override string StateName => _runtime?.StateName ?? string.Empty;
    /// <summary>
    /// HUDの読み取り専用窓口を取得する。
    /// </summary>
    public PlayerStatusPresenter Status => _runtime?.Status ?? throw new InvalidOperationException("Player is not started.");

    /// <summary>
    /// 死亡とTimeline無敵時間を判定する。
    /// </summary>
    protected override bool IsInvulnerable => !IsAlive || _runtime?.Invulnerable == true;

    /// <summary>
    /// 共通Characterを開始し、組立専用クラスからRuntimeを受け取る。
    /// </summary>
    public override void Start() {

        base.Start();
        _runtime = new PlayerRuntimeBuilder().WithActor(this).WithProfile(_profile).WithContext(Context).WithMovementReference(movementReference).WithEffects(effects?.GetComponent<EffectSpawner>()).WithIsActive(() => IsEffectivelyActive).Build();

    }
    /// <summary>
    /// 行動時間の取得口とFrame更新を接続する。
    /// </summary>
    /// <param name = "deltaSeconds">実時間</param>
    public override void Update(float deltaSeconds) => _runtime?.Update(deltaSeconds, ConsumeHitStop);
    /// <summary>
    /// 描画直前の同期を委譲する。
    /// </summary>
    public override void Render() => _runtime?.Render();
    /// <summary>
    /// 所有するRuntimeを終了してから共通Characterを解放する。
    /// </summary>
    public override void OnDestroy() {

        _runtime?.Dispose();
        _runtime = null;
        base.OnDestroy();

    }

    /// <summary>
    /// 無効化で期間と表示を解除する。
    /// </summary>
    /// <param name = "active">実効Active状態</param>
    protected override void OnActiveStateChanged(bool active) {

        base.OnActiveStateChanged(active);
        if (!active) {

            _runtime?.ClearPresentation();

        }

    }
    /// <summary>
    /// 被弾通知を行動部品へ渡す。
    /// </summary>
    /// <param name = "damage">被弾情報</param>
    protected override void OnDamaged(DamageInfo damage) => _runtime?.OnDamaged(damage);
    /// <summary>
    /// 回避成立候補を行動部品へ渡す。
    /// </summary>
    /// <param name = "attacker">攻撃者</param>
    protected override void OnAttackEvaded(Character attacker) => _runtime?.OnAttackEvaded(attacker);
    /// <summary>
    /// Hit Stopの再生停止を委譲する。
    /// </summary>
    /// <param name = "stopped">停止中か</param>
    protected override void OnHitStopChanged(bool stopped) => _runtime?.SetPaused(stopped);
    /// <summary>
    /// 設定を読み、共通Character値を返す。
    /// </summary>
    /// <param name = "profilePath">ProfileのPath</param>
    /// <returns>共通設定</returns>
    protected override CharacterSettings LoadSettings(string profilePath) {

        _profile = PlayerProfile.Load(Assets, profilePath);
        return _profile.Character;

    }
    /// <summary>
    /// 再戦の履歴解除を委譲する。
    /// </summary>
    protected override void OnReset() => _runtime?.Reset();

}
