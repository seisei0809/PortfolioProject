using Seisei3DActionGame.Assets;
using Seisei3DActionGame.Data;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// ドラゴンの周回・接近・離着陸と、移動先を選ぶ条件を定義する。
/// </summary>
public sealed class DragonFlightSettings {

    /// <summary>
    /// ステージの回廊の配置を取得または設定する。
    /// </summary>
    public DragonLaneSettings Lanes { get; set; } = new();
    /// <summary>
    /// 相手または地上の自分が回廊にいる間、候補から除く攻撃IDを取得または設定する。
    /// </summary>
    public List<string> RingExcludedAttacks { get; set; } = [];
    /// <summary>
    /// ホバーと移動に使う周回の円の、ステージの中心からの半径（m）を取得または設定する。中央の床より外側に置く。
    /// 回廊の上を飛ぶ時は、垂れた足や尾が回廊に入らないようorbitHeightを回廊の上面より十分に高くする。
    /// </summary>
    public float OrbitRadius { get; set; }
    /// <summary>
    /// 相手が一番外の回廊にいる時の周回半径（m）を取得または設定する。0なら通常の周回半径を使う。
    /// </summary>
    public float OuterOrbitRadius { get; set; }
    /// <summary>
    /// 周回の円の高さ（論理位置のWorldの高さ、m）を取得または設定する。円の下は空中なので、外側の回廊とほぼ同じ高さまで下げられる。
    /// </summary>
    public float OrbitHeight { get; set; }
    /// <summary>
    /// 回廊を横切って飛び移る時に、真っ直ぐの経路から山なりに上げる高さ（m）を取得または設定する。垂れた足や尾が回廊に入らない高さにする。
    /// </summary>
    public float CrossingHeight { get; set; }
    /// <summary>
    /// 1回のホバーで出す攻撃の回数を取得または設定する。この回数の攻撃を始めたら、攻撃後の構えから次の位置へ移る。
    /// </summary>
    public int HoverAttacks { get; set; }
    /// <summary>
    /// 1回のホバーで留まる秒数の上限を取得または設定する。攻撃できないまま（攻撃中の時間は含めない）この秒数が過ぎたら次の位置へ移る。
    /// </summary>
    public float HoverSeconds { get; set; }
    /// <summary>
    /// 飛び移る速さ（m/秒、経路に沿った平均の速さ）を取得または設定する。かかる秒数はdashMinSeconds〜dashMaxSecondsに収める。
    /// </summary>
    public float DashSpeed { get; set; }
    /// <summary>
    /// 飛び移るのにかける秒数の下限を取得または設定する。
    /// </summary>
    public float DashMinSeconds { get; set; }
    /// <summary>
    /// 飛び移るのにかける秒数の上限を取得または設定する。遠い時もこの秒数で着く（約1回の羽ばたき）。
    /// </summary>
    public float DashMaxSeconds { get; set; }
    /// <summary>
    /// 飛び移る間に進む向きへ体を回す速さ（度/秒）を取得または設定する。
    /// </summary>
    public float DashTurnSpeed { get; set; }
    /// <summary>
    /// 飛び移る先をプレイヤーの近くにする確率（0〜1）を取得または設定する。外れたら外側の回廊の離れた位置へ移る。
    /// </summary>
    public float ApproachChance { get; set; }
    /// <summary>
    /// 接近する時、中心から見たプレイヤーの方向からずらす角度（度）を取得または設定する。左右どちらかへずらし、真上には乗らない。
    /// </summary>
    public float ApproachAngle { get; set; }
    /// <summary>
    /// 移動する時に周回の円の上を回る角度の下限（度）を取得または設定する。
    /// </summary>
    public float RoamMinDegrees { get; set; }
    /// <summary>
    /// 移動する時に回る角度の上限（度）を取得または設定する。
    /// </summary>
    public float RoamMaxDegrees { get; set; }
    /// <summary>
    /// ホバーを終えた時に飛び移る確率（0〜1）を取得または設定する。外れたらその場でもう一度ホバーして攻撃を続ける。小さいほど移動が減る。
    /// </summary>
    public float MoveChance { get; set; }
    /// <summary>
    /// 1回の飛び移りで周回の円の上を回る角度の上限（度）を取得または設定する。接近の時もこれ以上は回らず、近くへだけ移る。
    /// </summary>
    public float MaxMoveDegrees { get; set; }
    /// <summary>
    /// 飛ぶ高さへ合わせる上下の速さ（m/秒）を取得または設定する。
    /// </summary>
    public float ClimbSpeed { get; set; }
    /// <summary>
    /// ホバー中に飛ぶ高さと半径へ寄り切るまでのおよその秒数を取得または設定する。
    /// </summary>
    public float HoverSettleSeconds { get; set; }
    /// <summary>
    /// ホバーを始めてから、周回半径へ寄り切る前でも攻撃してよくなるまでの秒数を取得または設定する。
    /// 中央から外周へ戻る長い移動の間も、攻撃が途切れないようにする。
    /// </summary>
    public float HoverAttackDelay { get; set; }
    /// <summary>
    /// ホバー中にプレイヤーの方へ向き直る速さ（度/秒）を取得または設定する。
    /// </summary>
    public float HoverTurnSpeed { get; set; }
    /// <summary>
    /// ホバーで攻撃を始めてよいとみなす、飛ぶ高さからのずれの上限（m）を取得または設定する。
    /// </summary>
    public float ArriveTolerance { get; set; }
    /// <summary>
    /// ホバーのClip名を取得または設定する。
    /// </summary>
    public string HoverClip { get; set; } = string.Empty;
    /// <summary>
    /// 飛び移る間に繰り返すClip名を取得または設定する。
    /// </summary>
    public string DashClip { get; set; } = string.Empty;
    /// <summary>
    /// 飛び移る最初に一度だけ流すClip名を取得または設定する。空ならdashClipから始める。終わったらdashClipの繰り返しへ切り替える。
    /// </summary>
    public string DashTransitionClip { get; set; } = string.Empty;
    /// <summary>
    /// 着いてホバーへ戻る時に一度だけ流す、体を起こして止まるClip名を取得または設定する。空ならすぐhoverClipへ戻る。
    /// </summary>
    public string ArriveTransitionClip { get; set; } = string.Empty;
    /// <summary>
    /// 中央の床へ降りて地上で攻撃する設定を取得または設定する。
    /// </summary>
    public DragonLandingSettings Landing { get; set; } = new();
    /// <summary>
    /// 外の回廊にとまって、回廊と一緒に回りながら攻撃する設定を取得または設定する。
    /// </summary>
    public DragonPerchSettings Perch { get; set; } = new();

    /// <summary>
    /// Pack内PathのJSONを読み、値を検証する。
    /// </summary>
    /// <param name="assets">Pack内のAssetの取得口</param>
    /// <param name="path">Packから読むAssetの相対Path</param>
    /// <returns>検証済みの設定</returns>
    public static DragonFlightSettings Load(AssetManager assets, string path) {

        SettingsValidation.Text(path, "DragonBossController.flight");
        DragonFlightSettings settings = DataSerializer.Load<DragonFlightSettings>(assets, path);
        SettingsValidation.Part(settings.Lanes, path + ".lanes");
        SettingsValidation.NotNull(settings.RingExcludedAttacks, path + ".ringExcludedAttacks", "回廊で除く攻撃には配列を指定してください。");
        foreach (string id in settings.RingExcludedAttacks) {

            SettingsValidation.Text(id, path + ".ringExcludedAttacks");

        }
        SettingsValidation.Number(settings.OrbitRadius, path + ".orbitRadius", settings.Lanes.CenterRadius, inclusiveMinimum: false);
        SettingsValidation.Number(settings.OuterOrbitRadius, path + ".outerOrbitRadius", 0.0f);
        SettingsValidation.Require(settings.OuterOrbitRadius == 0.0f || settings.OuterOrbitRadius > settings.Lanes.Lanes[^1].Outer,
            path + ".outerOrbitRadius", "0または一番外の回廊の外縁より大きい半径を指定してください。");
        SettingsValidation.Number(settings.OrbitHeight, path + ".orbitHeight", settings.Lanes.Lanes.Max(lane => lane.Top), inclusiveMinimum: false);
        SettingsValidation.Number(settings.CrossingHeight, path + ".crossingHeight", 0.0f);
        SettingsValidation.Require(settings.HoverAttacks >= 1, path + ".hoverAttacks", "1以上を指定してください。");
        SettingsValidation.Number(settings.HoverSeconds, path + ".hoverSeconds", 0.0f, inclusiveMinimum: false);
        SettingsValidation.Number(settings.DashSpeed, path + ".dashSpeed", 0.0f, inclusiveMinimum: false);
        SettingsValidation.Number(settings.DashMinSeconds, path + ".dashMinSeconds", 0.0f, inclusiveMinimum: false);
        SettingsValidation.Number(settings.DashMaxSeconds, path + ".dashMaxSeconds", settings.DashMinSeconds);
        SettingsValidation.Number(settings.DashTurnSpeed, path + ".dashTurnSpeed", 0.0f, inclusiveMinimum: false);
        SettingsValidation.Number(settings.ApproachChance, path + ".approachChance", 0.0f, 1.0f);
        SettingsValidation.Number(settings.ApproachAngle, path + ".approachAngle", 0.0f, 180.0f);
        SettingsValidation.Number(settings.RoamMinDegrees, path + ".roamMinDegrees", 0.0f, 180.0f);
        SettingsValidation.Number(settings.RoamMaxDegrees, path + ".roamMaxDegrees", settings.RoamMinDegrees, 180.0f);
        SettingsValidation.Number(settings.MoveChance, path + ".moveChance", 0.0f, 1.0f);
        SettingsValidation.Number(settings.MaxMoveDegrees, path + ".maxMoveDegrees", settings.RoamMaxDegrees, 180.0f);
        SettingsValidation.Number(settings.ClimbSpeed, path + ".climbSpeed", 0.0f, inclusiveMinimum: false);
        SettingsValidation.Number(settings.HoverSettleSeconds, path + ".hoverSettleSeconds", 0.0f, inclusiveMinimum: false);
        SettingsValidation.Number(settings.HoverAttackDelay, path + ".hoverAttackDelay", 0.0f);
        SettingsValidation.Number(settings.HoverTurnSpeed, path + ".hoverTurnSpeed", 0.0f, inclusiveMinimum: false);
        SettingsValidation.Number(settings.ArriveTolerance, path + ".arriveTolerance", 0.0f, inclusiveMinimum: false);
        SettingsValidation.Text(settings.HoverClip, path + ".hoverClip");
        SettingsValidation.Text(settings.DashClip, path + ".dashClip");
        SettingsValidation.NotNull(settings.DashTransitionClip, path + ".dashTransitionClip", "Clip名を指定してください。使わない場合は空文字にしてください。");
        SettingsValidation.NotNull(settings.ArriveTransitionClip, path + ".arriveTransitionClip", "Clip名を指定してください。使わない場合は空文字にしてください。");
        SettingsValidation.Part(settings.Landing, path + ".landing");
        SettingsValidation.Require(settings.Landing.Radius < settings.Lanes.CenterRadius, path + ".landing.radius", "中央の床の半径より小さくしてください。");
        SettingsValidation.Require(settings.Lanes.Lanes.All(lane => lane.Outer - lane.Inner > settings.Landing.EdgeMargin * 2.0f),
            path + ".landing.edgeMargin", "回廊の幅の半分より小さくしてください。");
        SettingsValidation.Part(settings.Perch, path + ".perch");
        SettingsValidation.Require(settings.Perch.Lane < settings.Lanes.Lanes.Count, path + ".perch.lane", "lanesの番号を指定してください。");
        return settings;

    }

}
