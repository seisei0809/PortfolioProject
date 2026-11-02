using Seisei3DActionGame.Assets;
using Seisei3DActionGame.Data;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// オーク戦で使う両者の演出と、オークの攻撃への参照関係を保持する。
/// </summary>
public sealed class OrcBattleSettings {

    /// <summary>
    /// せめぎあいの入力・姿勢・時間設定を保持する。
    /// </summary>
    public OrcQteSettings Qte { get; set; } = new();
    /// <summary>
    /// 形態の区切りの両者の演出を保持する。
    /// </summary>
    public OrcPhaseBreakSettings PhaseBreak { get; set; } = new();
    /// <summary>
    /// 最後の両者の演出を保持する。
    /// </summary>
    public OrcFinishSettings Finish { get; set; } = new();
    /// <summary>
    /// せめぎあいで使う構図を保持する。
    /// </summary>
    public OrcClashCameraSettings ClashCamera { get; set; } = new();
    /// <summary>
    /// 接点で再生するEffectの設定を保持する。
    /// </summary>
    public ClashEffectSettings Effects { get; set; } = new();

    /// <summary>
    /// このステージでボスが使えるWorld座標の一覧を保持する。
    /// </summary>
    public BossStageSettings Stage { get; set; } = new();
    /// <summary>
    /// Sceneが指定した演出を読み、参加するボスとの参照関係を検証する。
    /// </summary>
    /// <param name="assets">Assetの読込元</param>
    /// <param name="path">演出設定のPack内Path</param>
    /// <param name="boss">参加するボスの設定</param>
    /// <returns>検証済みの演出設定</returns>
    public static OrcBattleSettings Load(AssetManager assets, string path, BossProfile boss) {

        OrcBattleSettings settings = DataSerializer.Load<OrcBattleSettings>(assets, path);
        SettingsValidation.Part(settings.Stage, path + ".stage");
        SettingsValidation.Part(settings.Qte, path + ".qte");
        SettingsValidation.Part(settings.PhaseBreak, path + ".phaseBreak");
        SettingsValidation.Part(settings.Finish, path + ".finish");
        SettingsValidation.Part(settings.ClashCamera, path + ".clashCamera");
        SettingsValidation.Part(settings.Effects, path + ".effects");
        SettingsValidation.Require(
            boss.Attacks.Any(attack => attack.Id == settings.Finish.Aerial.Opening.SlashAttack && attack.FlyingSlash is not null),
            path + ".finish.aerial.opening.slashAttack",
            "flyingSlashが設定された攻撃を指定してください。");
        return settings;

    }

}
