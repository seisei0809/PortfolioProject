using System.Numerics;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// ドラゴンの接地・飛行姿勢・残留攻撃を、調整操作へ接続する。
/// </summary>
internal sealed class EditorDragonBossPreview : EditorBossPreview {
    /// <summary>
    /// 接地と固有攻撃を操作するドラゴンを保持する。
    /// </summary>
    private readonly DragonBossController dragon;

    /// <summary>
    /// 実際の接地状態から、空中で待機する必要があるかを取得する。
    /// </summary>
    protected override bool IsAirborne => !dragon.Footing.OnFloor;

    /// <summary>
    /// 調整対象のドラゴンを受け取る。
    /// </summary>
    /// <param name="dragon">操作するドラゴン</param>
    /// <param name="idleClip">地上で待機するときのClip名</param>
    internal EditorDragonBossPreview(DragonBossController dragon, string idleClip) : base(dragon, idleClip) {

        this.dragon = dragon;

    }
    /// <summary>
    /// 着地チェッカーを通して床へ置いてから、待機とHUDを準備する。
    /// </summary>
    internal override void Initialize() {

        dragon.Footing.SettleOnFloor(dragon, 0, false);
        base.Initialize();

    }
    /// <summary>
    /// 選んだ攻撃の前提となる地上・空中姿勢へ移す。
    /// </summary>
    /// <param name="settings">開始姿勢を定める攻撃設定</param>
    internal override void PrepareAttack(BossAttackSettings settings) {

        // 攻撃実装は共用し、鑑賞を始める姿勢と高さだけを調整する。
        if (settings.Stance == "air") {

            dragon.Footing.LeaveFloor(dragon);
            dragon.Motor.Teleport(new Vector3(0, 9, 22));

        }
        else {

            dragon.Footing.SettleOnFloor(dragon, 0, false);

        }

        base.PrepareAttack(settings);

    }
    /// <summary>
    /// 通常の攻撃設定に加え、隕石と残留領域の設定を検証する。
    /// </summary>
    /// <param name="profile">未保存の変更を含むProfile</param>
    internal override void Validate(BossProfile profile) {

        base.Validate(profile);
        foreach (BossAttackSettings settings in profile.Attacks.Where(value => value.Type == "dragonCaldera")) {

            _ = DragonCalderaSettings.Load(dragon, settings.Settings);

        }

    }

    /// <summary>
    /// 共通の攻撃と、ドラゴンが保持する残留領域を停止する。
    /// </summary>
    protected override void ClearEffects() {

        base.ClearEffects();
        dragon.StopPersistentAttacks();

    }

}
