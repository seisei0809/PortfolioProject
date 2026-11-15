using Seisei3DActionGame.Assets;
using Seisei3DActionGame.Data;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 隕石の雨の設定。大きさの種類ごとの弾と落ちる秒数、決めた時刻ごとに落とす波の並びを持つ。
/// 隕石はどこへ落ちるかがモーションから分からないので、全部に着弾点の円の予告を出す。
/// </summary>
public sealed class DragonMeteorSettings : IValidatable {

    /// <summary>
    /// 隕石の大きさの種類を取得または設定する。
    /// </summary>
    public List<DragonMeteorKind> Kinds { get; set; } = [];
    /// <summary>
    /// 落とす波を時刻の順に取得または設定する。
    /// </summary>
    public List<DragonMeteorWave> Waves { get; set; } = [];
    /// <summary>
    /// 着弾点からどれだけ上で隕石を出すか（m）を取得または設定する。
    /// </summary>
    public float DropHeight { get; set; }
    /// <summary>
    /// 出す位置を着弾点からステージの中央の側へずらす距離（m）を取得または設定する。中央の空から四方へ散って落ちるように見せる。
    /// </summary>
    public float Drift { get; set; }
    /// <summary>
    /// ステージのどこかを狙う隕石を、中央の床へ落とす割合（0から1）を取得または設定する。残りは回廊へ落とす。
    /// </summary>
    public float CenterShare { get; set; }
    /// <summary>
    /// 中央の床へ落とす隕石の、床の半径に対する最大の距離の割合を取得または設定する。縁の外へ落とさないため1未満にする。
    /// </summary>
    public float CenterReach { get; set; }

    /// <summary>
    /// 全波の最後の隕石を出す時刻を取得する。
    /// </summary>
    internal float LastLaunch => Waves.Count == 0 ? 0.0f : Waves.Max(wave => wave.Time + wave.Spacing * (wave.Count - 1));

    /// <summary>
    /// Pack内PathのJSONを読み、値を検証する。
    /// </summary>
    /// <param name="assets">Pack内のAssetの取得口</param>
    /// <param name="path">Packから読むAssetの相対Path</param>
    /// <returns>検証済みの設定</returns>
    public static DragonMeteorSettings Load(AssetManager assets, string path) {

        SettingsValidation.Text(path, "dragonMeteor.settings");
        DragonMeteorSettings settings = DataSerializer.Load<DragonMeteorSettings>(assets, path);
        settings.Validate(path);
        return settings;

    }
    /// <summary>
    /// 種類と波の内容を検証する。
    /// </summary>
    /// <param name="path">設定元のPath</param>
    public void Validate(string path) {

        SettingsValidation.Require(Kinds.Count > 0, path + ".kinds", "隕石の種類を1つ以上指定してください。");
        SettingsValidation.Require(Waves.Count > 0, path + ".waves", "波を1つ以上指定してください。");
        SettingsValidation.Number(DropHeight, path + ".dropHeight", 0.0f, inclusiveMinimum: false);
        SettingsValidation.Number(Drift, path + ".drift", 0.0f);
        SettingsValidation.Number(CenterShare, path + ".centerShare", 0.0f, 1.0f);
        SettingsValidation.Number(CenterReach, path + ".centerReach", 0.0f, 1.0f, inclusiveMinimum: false);
        for (int index = 0; index < Kinds.Count; ++index) {

            DragonMeteorKind kind = Kinds[index];
            string kindPath = $"{path}.kinds[{index}]";
            SettingsValidation.Text(kind.Id, kindPath + ".id");
            SettingsValidation.Number(kind.FallSeconds, kindPath + ".fallSeconds", 0.0f, inclusiveMinimum: false);
            SettingsValidation.Require(kind.Projectile is not null, kindPath + ".projectile", "隕石の弾を指定してください。");
            if (kind.Projectile is { } projectile) {

                ProjectileEventHandler.Validate(projectile, kindPath + ".projectile");

            }

        }

        float previous = float.NegativeInfinity;
        for (int index = 0; index < Waves.Count; ++index) {

            DragonMeteorWave wave = Waves[index];
            string wavePath = $"{path}.waves[{index}]";
            SettingsValidation.Require(wave.Time >= previous, wavePath + ".time", "時刻の順に並べてください。");
            previous = wave.Time;
            SettingsValidation.Require(Kinds.Any(kind => kind.Id == wave.Kind), wavePath + ".kind", $"kindsに無い種類です: {wave.Kind}");
            SettingsValidation.Require(wave.Count >= 1, wavePath + ".count", "1以上を指定してください。");
            SettingsValidation.Number(wave.Spacing, wavePath + ".spacing", 0.0f);
            SettingsValidation.Number(wave.Scatter, wavePath + ".scatter", 0.0f);
            SettingsValidation.Require(Enum.IsDefined(wave.Target), wavePath + ".target", "playerかarenaを指定してください。");

        }

    }

}

/// <summary>
/// 隕石の大きさの種類1つ。
/// </summary>
public sealed class DragonMeteorKind {

    /// <summary>
    /// 波から指す名前を取得または設定する。
    /// </summary>
    public string Id { get; set; } = string.Empty;
    /// <summary>
    /// 出てから着弾するまでの秒数を取得または設定する。予告の円はこの秒数で溜まる。
    /// </summary>
    public float FallSeconds { get; set; }
    /// <summary>
    /// 隕石の弾の設定を取得または設定する。telegraphをtrueにすると着弾点に円を出す。
    /// </summary>
    public ProjectileTimelineEvent? Projectile { get; set; }

}

/// <summary>
/// 決めた時刻に落とす隕石のまとまり1つ。
/// </summary>
public sealed class DragonMeteorWave {

    /// <summary>
    /// 雨の開始からの秒数を取得または設定する。
    /// </summary>
    public float Time { get; set; }
    /// <summary>
    /// 隕石の種類の名前を取得または設定する。
    /// </summary>
    public string Kind { get; set; } = string.Empty;
    /// <summary>
    /// 落とす数を取得または設定する。
    /// </summary>
    public int Count { get; set; } = 1;
    /// <summary>
    /// 1つずつ出す間隔（秒）を取得または設定する。
    /// </summary>
    public float Spacing { get; set; }
    /// <summary>
    /// 狙いを取得または設定する。player：その時のプレイヤーの足元の周り、arena：ステージのどこか。
    /// </summary>
    public DragonMeteorTarget Target { get; set; } = DragonMeteorTarget.Arena;
    /// <summary>
    /// playerを狙う時、足元からばらつかせる半径（m）を取得または設定する。0なら足元ちょうど。
    /// </summary>
    public float Scatter { get; set; }

}
