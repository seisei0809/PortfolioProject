namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 急降下を上昇・構え・降下・着地の4段階で実行する。
/// </summary>
internal sealed class DragonDiveAttack : DragonAttack {

    /// <summary>
    /// 上昇・構え・降下・着地で共有する、所有者・設定・着地点。
    /// </summary>
    private readonly DragonDiveContext _context;
    /// <summary>
    /// 急降下一回の4段階。現在の段階だけを更新する。
    /// </summary>
    private readonly StepSequence<DragonDiveStep> _steps;

    /// <summary>
    /// 降下中だけ小さな被弾による中断を防ぐ。
    /// </summary>
    internal override bool IsUninterruptible => _steps.Current?.IsUninterruptible ?? false;
    /// <summary>
    /// 経路が高さを更新するため、通常の重力を重ねない。
    /// </summary>
    internal override bool UsesGravity => false;
    /// <summary>
    /// 拘束の間は上昇・構え・降下を止め、着弾点へ着く前に着弾や着地へ進まないようにする。
    /// </summary>
    internal override bool PausesWhenRestricted => _steps.Current?.PausesWhenHeld ?? false;

    /// <summary>
    /// 専用設定と、着地点を共有する4段階を組み立てる。
    /// </summary>
    /// <param name="owner">攻撃するドラゴン</param>
    /// <param name="settings">Profile上の技の設定</param>
    internal DragonDiveAttack(DragonBossController owner, BossAttackSettings settings) : base(owner, settings) {

        _context = new DragonDiveContext(owner, DragonDiveSettings.Load(owner.AssetManager, settings.Settings), settings);
        _steps = new StepSequence<DragonDiveStep>([new DragonDiveRiseStep(_context), new DragonDiveHangStep(_context),
            new DragonDiveDropStep(_context), new DragonDiveLandStep(_context)]);

    }
    /// <summary>
    /// 攻撃の設定がsettingsを持つかを検証する。
    /// </summary>
    /// <param name="settings">攻撃の設定</param>
    /// <param name="path">検証結果に添えるPath</param>
    internal static void Validate(BossAttackSettings settings, string path) => SettingsValidation.Require(settings.Settings.Length > 0 && settings.Leap is null
        && settings.FlyingSlash is null, path, "settingsに急降下の設定のPathを指定してください。leapとflyingSlashは使えません。");
    /// <summary>
    /// 前回の着地点を解除し、上昇の段階から始める。
    /// </summary>
    internal override void Enter() {

        _context.Reset();
        _steps.Begin();

    }
    /// <summary>
    /// 現在の段階を進め、着地または通常着地への引き渡しを終えたか返す。
    /// </summary>
    /// <param name="deltaSeconds">このFrameのボスの行動秒数</param>
    /// <returns>急降下一回を終えたか</returns>
    internal override bool Tick(float deltaSeconds) => _context.Aborted || _steps.Tick(deltaSeconds);
    /// <summary>
    /// 降下中の予告と効果を含め、実行中の段階を終了する。
    /// </summary>
    internal override void Exit() => _steps.Stop();
    /// <summary>
    /// 拘束で動かされた今の位置から、現在の段階の移動を続ける。
    /// </summary>
    internal override void ResumeAfterHold() => _steps.Current?.ResumeAfterHold();

}
