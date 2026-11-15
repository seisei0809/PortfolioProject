namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 固定進路の突進を、溜め・走行・転倒・起き上がりの4段階で実行する。
/// </summary>
internal sealed class DragonChargeAttack : DragonAttack {

    /// <summary>
    /// 溜め・走行・転倒・起き上がりの順序。実行中の段階だけを更新する。
    /// </summary>
    private readonly StepSequence<DragonChargeStep> _steps;

    /// <summary>
    /// 実行中の段階が被弾で中断されないかを取得する。
    /// </summary>
    internal override bool IsUninterruptible => _steps.Current?.IsUninterruptible ?? false;
    /// <summary>
    /// 各段階が床上の高さを決めるため、通常の重力を重ねない。
    /// </summary>
    internal override bool UsesGravity => false;

    /// <summary>
    /// 突進の設定を読み、共有する進路と4段階を組み立てる。
    /// </summary>
    /// <param name="owner">攻撃するドラゴン</param>
    /// <param name="settings">Profile上の技の設定</param>
    internal DragonChargeAttack(DragonBossController owner, BossAttackSettings settings) : base(owner, settings) {

        DragonChargeContext context = new(owner, DragonChargeSettings.Load(owner.AssetManager, settings.Settings));
        _steps = new StepSequence<DragonChargeStep>([new DragonChargePrepareStep(context), new DragonChargeRunStep(context),
            new DragonChargeTripStep(context), new DragonChargeRecoverStep(context)]);

    }
    /// <summary>
    /// 攻撃の設定がsettingsを持つかを検証する。
    /// </summary>
    /// <param name="settings">攻撃の設定</param>
    /// <param name="path">検証結果に添えるPath</param>
    internal static void Validate(BossAttackSettings settings, string path) => SettingsValidation.Require(settings.Settings.Length > 0 && settings.Leap is null
        && settings.FlyingSlash is null, path, "settingsに突進の設定のPathを指定してください。leapとflyingSlashは使えません。");
    /// <summary>
    /// 溜めの段階から突進一回の実行を始める。
    /// </summary>
    internal override void Enter() => _steps.Begin();
    /// <summary>
    /// 現在の段階だけを進め、起き上がりが終わったら完了を返す。
    /// </summary>
    /// <param name="deltaSeconds">このFrameのボスの行動秒数</param>
    /// <returns>突進一回を終えたか</returns>
    internal override bool Tick(float deltaSeconds) => _steps.Tick(deltaSeconds);
    /// <summary>
    /// 中断時にも現在の段階の表示を一度だけ片付ける。
    /// </summary>
    internal override void Exit() => _steps.Stop();

}
