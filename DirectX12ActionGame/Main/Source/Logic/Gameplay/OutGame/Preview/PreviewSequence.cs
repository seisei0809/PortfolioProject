using System.Numerics;
using Seisei3DActionGame.Data;
using Seisei3DActionGame.Assets;

namespace Seisei3DActionGame.Application;

/// <summary>
/// 人物の表示とカメラのカット列を定義する。
/// </summary>
internal sealed class PreviewSequence {

    /// <summary>
    /// 画面から指定する識別子を取得または設定する。
    /// </summary>
    public string Id { get; set; } = string.Empty;
    /// <summary>
    /// 表示する風景の配置グループを取得または設定する。
    /// </summary>
    public string Variant { get; set; } = "forest";
    /// <summary>
    /// プレイヤーを表示するかを取得または設定する。
    /// </summary>
    public bool ShowPlayer { get; set; }
    /// <summary>
    /// 繰り返すカメラのカットを取得または設定する。
    /// </summary>
    public List<PreviewShot> Shots { get; set; } = [];

    /// <summary>
    /// 再生できるカット列だけをPackから読み込み、未設定や不完全な列を除外する。
    /// </summary>
    /// <param name="assets">Packの読み込み口</param>
    /// <returns>有効なカット列の識別子と定義</returns>
    internal static Dictionary<string, PreviewSequence> Load(AssetManager assets) {

        // 未設定の列は登録せず、識別子の衝突を設定誤りとして検出する。
        List<PreviewSequence> items = DataSerializer.Load<List<PreviewSequence>>(assets, "FrontEnd/Preview.json");
        PreviewSequence[] named = items.Where(item => item is not null && !string.IsNullOrWhiteSpace(item.Id)).ToArray();
        if (named.Select(item => item.Id).Distinct(StringComparer.Ordinal).Count() != named.Length) {

            throw new InvalidDataException("背景演出の識別子を重複させないでください。");

        }
        return named.Where(item => item.IsConfigured()).ToDictionary(item => item.Id, StringComparer.Ordinal);

    }

    /// <summary>
    /// 尺・画角・座標が揃い、再生できるカットが1件以上あるかを調べる。
    /// </summary>
    /// <returns>すべてのカットを安全に再生できる場合はtrue</returns>
    private bool IsConfigured() {

        // 不完全な列をロード失敗にせず、ComingSoonの背景として除外する。
        return Shots is { Count: > 0 } && Shots.All(shot => shot is not null
            && float.IsFinite(shot.Seconds) && shot.Seconds > 0
            && float.IsFinite(shot.Fov) && shot.Fov >= 20 && shot.Fov <= 100
            && new[] { shot.EyeStart, shot.EyeEnd, shot.LookStart,
                shot.LookEnd }.All(value => value is { Length: 3 } && value.All(float.IsFinite))
            && Vector3.DistanceSquared(new Vector3(shot.EyeStart), new Vector3(shot.LookStart)) > 0.0001f
            && Vector3.DistanceSquared(new Vector3(shot.EyeEnd), new Vector3(shot.LookEnd)) > 0.0001f);

    }

}
