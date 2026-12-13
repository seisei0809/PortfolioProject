namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 魔王（神）の動き方。歩かず、攻撃と攻撃の間に決まった場所へ瞬間移動する。
/// 張り付かれている時ほどよく移り、移動の間は攻撃を始めない。
/// </summary>
internal sealed class DemonGodLocomotion : BossLocomotion {

    /// <summary>
    /// 動かすボスを保持する。
    /// </summary>
    private readonly DemonGodBossController _god;
    /// <summary>
    /// 瞬間移動の設定を保持する。
    /// </summary>
    private readonly DemonGodWarpSettings _settings;
    /// <summary>
    /// 瞬間移動を保持する。
    /// </summary>
    private readonly DemonGodWarp _warp;
    /// <summary>
    /// 瞬間移動していない間の向きと構えを受け持つ動き方を保持する。
    /// </summary>
    private readonly BossWalkLocomotion _float = new();
    /// <summary>
    /// 最後に瞬間移動してから始めた攻撃の回数を保持する。
    /// </summary>
    private int _attacks;
    /// <summary>
    /// 次の瞬間移動の抽選へ入るまでに必要な攻撃の回数を保持する。開始時と瞬間移動のたびに引き直す。
    /// </summary>
    private int _requiredAttacks;
    /// <summary>
    /// 同じ更新の中で、向きを合わせる処理が瞬間移動を進め終えたかを保持する。
    /// </summary>
    private bool _ticked;

    /// <summary>
    /// 状態の表示名を取得する。
    /// </summary>
    internal override string DisplayName => _warp.Active ? "Warp" : _float.DisplayName;
    /// <summary>
    /// 近づこうとしている秒数を取得する。
    /// </summary>
    internal override float ApproachSeconds => _warp.Active ? 0.0f : _float.ApproachSeconds;

    /// <summary>
    /// 動かすボスと設定を受け取る。
    /// </summary>
    /// <param name="god">動かすボス</param>
    /// <param name="settings">瞬間移動の設定</param>
    /// <param name="warp">瞬間移動</param>
    internal DemonGodLocomotion(DemonGodBossController god, DemonGodWarpSettings settings, DemonGodWarp warp) {

        _god = god;
        _settings = settings;
        _warp = warp;
        _requiredAttacks = settings.RollAttacksBeforeWarp();

    }

    /// <summary>
    /// 瞬間移動の間は攻撃を選ばない。
    /// </summary>
    /// <param name="owner">ボス</param>
    /// <param name="attack">調べる攻撃</param>
    /// <returns>選んでよいか</returns>
    internal override bool AllowsAttack(BossController owner, BossAttackSettings attack) => !_warp.Active && _float.AllowsAttack(owner, attack);
    /// <summary>
    /// 攻撃の合間に入った時、確率で瞬間移動を始める。
    /// </summary>
    /// <param name="owner">ボス</param>
    internal override void Begin(BossController owner) {

        _float.Begin(owner);
        _ticked = false;
        // 引いた回数だけ攻撃するまでと、拘束されている間は動かない。
        if (_attacks < _requiredAttacks || owner.IsMovementRestricted) {

            return;

        }

        float chance = _attacks >= _settings.MaximumAttacks ? 1.0f
            : owner.DistanceToTarget <= _settings.CloseDistance ? _settings.CloseChance : _settings.FarChance;
        if (Random.Shared.NextSingle() < chance && _warp.TryBegin(_god)) {

            _attacks = 0;
            _requiredAttacks = _settings.RollAttacksBeforeWarp();

        }

    }
    /// <summary>
    /// 攻撃の合間を抜ける時、途中の瞬間移動を終わらせる。
    /// </summary>
    /// <param name="owner">ボス</param>
    internal override void End(BossController owner) {

        _warp.Finish(_god);
        _float.End(owner);

    }
    /// <summary>
    /// その場で待つ。瞬間移動の途中なら進める。
    /// </summary>
    /// <param name="owner">ボス</param>
    /// <param name="deltaSeconds">経過秒数</param>
    internal override void Hold(BossController owner, float deltaSeconds) {

        if (!Advance(deltaSeconds)) {

            _float.Hold(owner, deltaSeconds);

        }

    }
    /// <summary>
    /// プレイヤーへ向く。瞬間移動の途中なら進める。
    /// </summary>
    /// <param name="owner">ボス</param>
    /// <param name="deltaSeconds">経過秒数</param>
    internal override void Face(BossController owner, float deltaSeconds) {

        if (Advance(deltaSeconds)) {

            // 同じ更新で続けて呼ばれるHoldやApproachでは進めない。
            _ticked = true;

        }
        else {

            _float.Face(owner, deltaSeconds);

        }

    }
    /// <summary>
    /// 攻撃を始めてよい位置にいるか調べる。
    /// </summary>
    /// <param name="owner">ボス</param>
    /// <returns>始めてよいか</returns>
    internal override bool ReadyToAttack(BossController owner) => !_warp.Active && _float.ReadyToAttack(owner);
    /// <summary>
    /// 攻撃できる位置を待つ。瞬間移動の途中なら進める。
    /// </summary>
    /// <param name="owner">ボス</param>
    /// <param name="deltaSeconds">経過秒数</param>
    /// <param name="distance">プレイヤーまでの水平の距離</param>
    /// <param name="angle">正面からの角度</param>
    internal override void Approach(BossController owner, float deltaSeconds, float distance, float angle) {

        if (!Advance(deltaSeconds)) {

            _float.Approach(owner, deltaSeconds, distance, angle);

        }

    }
    /// <summary>
    /// 攻撃の回数を数える。
    /// </summary>
    /// <param name="owner">ボス</param>
    internal override void OnAttackStarted(BossController owner) {

        _attacks++;
        _float.OnAttackStarted(owner);

    }
    /// <summary>
    /// 再戦のために初期状態へ戻す。
    /// </summary>
    internal override void Reset() {

        _attacks = 0;
        _requiredAttacks = _settings.RollAttacksBeforeWarp();
        _warp.Finish(_god);
        _float.Reset();

    }

    /// <summary>
    /// 瞬間移動を進める。
    /// </summary>
    /// <param name="deltaSeconds">経過秒数</param>
    /// <returns>この更新を瞬間移動に使ったか</returns>
    private bool Advance(float deltaSeconds) {

        if (_ticked) {

            _ticked = false;
            return true;

        }

        if (!_warp.Active) {

            return false;

        }

        _warp.Tick(_god, deltaSeconds);
        return true;

    }

}
