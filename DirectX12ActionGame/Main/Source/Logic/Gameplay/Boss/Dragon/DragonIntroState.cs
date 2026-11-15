namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// ドラゴンの登場演出が終わるまで、無敵で何もせずに待つ状態。位置と向き・アニメーションは演出側が動かす。
/// 咆哮の声に合わせて称号と名前を出し、演出が終わったらそれを消して、正面をプレイヤーへ合わせ、HUDを出して待機へ進む。
/// </summary>
internal sealed class DragonIntroState : IBossState {

    /// <summary>
    /// 終わりを待つ登場演出を保持する。
    /// </summary>
    private readonly DragonIntroCinematic _cinematic;
    /// <summary>
    /// 称号と名前を出す台本の時刻を保持する。
    /// </summary>
    private readonly float _nameAt;
    /// <summary>
    /// 称号と名前を出したかを保持する。
    /// </summary>
    private bool _named;

    /// <summary>
    /// 登場の表示名を取得する。
    /// </summary>
    public string DisplayName => "Intro";
    /// <summary>
    /// 登場の間は被弾の反応を受けない。
    /// </summary>
    public bool ReactsToDamage => false;

    /// <summary>
    /// 待つ演出と、称号と名前を出す時刻で初期化する。
    /// </summary>
    /// <param name="cinematic">終わりを待つ登場演出</param>
    /// <param name="nameAt">称号と名前を出す台本の時刻</param>
    internal DragonIntroState(DragonIntroCinematic cinematic, float nameAt) {

        _cinematic = cinematic;
        _nameAt = nameAt;

    }
    /// <summary>
    /// 登場の間は攻撃を受け付けず、残っている判定を消す。
    /// </summary>
    /// <param name="owner">ボス</param>
    public void Enter(BossController owner) {

        owner.ScriptedInvulnerable = true;
        owner.Strikes.Clear();
        _named = false;

    }
    /// <summary>
    /// 咆哮の時刻で称号と名前を出し、演出の終わりを待って戦闘を始める。
    /// </summary>
    /// <param name="owner">ボス</param>
    /// <param name="deltaSeconds">このFrameで進める秒数</param>
    public void Tick(BossController owner, float deltaSeconds) {

        if (!_named && _cinematic.Elapsed >= _nameAt) {

            owner.TitleCardShown = true;
            _named = true;

        }
        if (!_cinematic.Finished) {

            return;

        }

        // 演出は向きを表示へ直接書くので、論理の向きをプレイヤーへ合わせ直してから行動を始める。
        owner.FaceTarget(360.0f);
        owner.StatusPresenter.ShowHud();
        owner.NextRecovery = owner.Phase.RecoverySeconds;
        owner.ChangeState(owner.IdleState);

    }
    /// <summary>
    /// 無敵を解き、称号と名前を消す。
    /// </summary>
    /// <param name="owner">ボス</param>
    public void Exit(BossController owner) {

        owner.ScriptedInvulnerable = false;
        owner.TitleCardShown = false;

    }

}
