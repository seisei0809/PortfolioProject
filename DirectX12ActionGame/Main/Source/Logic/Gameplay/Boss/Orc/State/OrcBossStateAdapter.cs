using System.Numerics;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// オーク専用の状態を、ボス共通のStateMachineで扱える状態へ変換する。
/// 生成時に対象を固定し、状態の各通知を同じオークへ渡す。
/// </summary>
internal sealed class OrcBossStateAdapter : IBossState {

    /// <summary>
    /// 変換元のオーク専用の状態を保持する。
    /// </summary>
    private readonly IOrcBossState _state;
    /// <summary>
    /// 状態を所有するオーク。共通の状態機械と同じ寿命で参照する。
    /// </summary>
    private readonly OrcBossController _owner;

    /// <summary>
    /// HUDへ出す状態名を取得する。
    /// </summary>
    public string DisplayName => _state.DisplayName;
    /// <summary>
    /// 怯みを受け付けないかを取得する。
    /// </summary>
    public bool PreventsFlinch => _state.PreventsFlinch;
    /// <summary>
    /// 被弾で反応を受けるかを取得する。
    /// </summary>
    public bool ReactsToDamage => _state.ReactsToDamage;
    /// <summary>
    /// Breakへ移ることを受け入れるかを取得する。
    /// </summary>
    public bool AcceptsBreak => _state.AcceptsBreak;
    /// <summary>
    /// 段階の気の扱いを取得する。
    /// </summary>
    public BossAuraMode AuraMode => _state.AuraMode;
    /// <summary>
    /// 変換元の状態を取得する。
    /// </summary>
    internal IOrcBossState State => _state;

    /// <summary>
    /// 変換元の状態を受け取る。
    /// </summary>
    /// <param name="owner">状態を所有するオーク</param>
    /// <param name="state">オーク専用の状態</param>
    internal OrcBossStateAdapter(OrcBossController owner, IOrcBossState state) {

        ArgumentValidation.NotNull(state);
        _owner = owner;
        _state = state;

    }

    /// <summary>
    /// 状態へ入る。
    /// </summary>
    /// <param name="owner">ボス</param>
    public void Enter(BossController owner) => _state.Enter(_owner);
    /// <summary>
    /// 状態を進める。
    /// </summary>
    /// <param name="owner">ボス</param>
    /// <param name="deltaSeconds">このボスの時間で進める秒数</param>
    public void Tick(BossController owner, float deltaSeconds) => _state.Tick(_owner, deltaSeconds);
    /// <summary>
    /// 状態から出る。
    /// </summary>
    /// <param name="owner">ボス</param>
    public void Exit(BossController owner) => _state.Exit(_owner);
    /// <summary>
    /// 現在の段階を戦闘時間へ含めるかを返す。
    /// </summary>
    /// <param name="owner">ボス</param>
    /// <returns>計測を進めるならtrue</returns>
    public bool CountsBattleTime(BossController owner) => _state.CountsBattleTime(_owner);
    /// <summary>
    /// Native Animationの更新後の同期を行う。
    /// </summary>
    /// <param name="owner">ボス</param>
    public void LateSync(BossController owner) => _state.LateSync(_owner);
    /// <summary>
    /// 照明に使う接点の位置を取得する。
    /// </summary>
    /// <param name="owner">ボス</param>
    /// <returns>接点の位置。無ければnull</returns>
    public Vector3? LightContact(BossController owner) => _state.LightContact(_owner);

}
