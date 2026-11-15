using Seisei3DActionGame.Data;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// ドラゴンが飛ぶ時の目安にするステージの回廊の配置。ステージの形なのでステージ側（Environments）に置く。
/// 回廊はステージの中心から同心円に並び、内側から順に番号を付ける。
/// </summary>
public sealed class DragonLaneSettings : IValidatable {

    /// <summary>
    /// 回廊が回る中心（WorldのXとZ）を取得または設定する。
    /// </summary>
    public float[] Center { get; set; } = [0.0f, 0.0f];
    /// <summary>
    /// 回廊の内側にある、回らない中央の床の半径（m）を取得または設定する。
    /// </summary>
    public float CenterRadius { get; set; }
    /// <summary>
    /// 中央隕石を呼ぶ、登場方向の遠方のWorld座標を取得または設定する。
    /// </summary>
    public float[] CalderaCastPosition { get; set; } = [];
    /// <summary>
    /// 内側から順の回廊の一覧を取得または設定する。
    /// </summary>
    public List<DragonLane> Lanes { get; set; } = [];

    /// <summary>
    /// 中心からの水平距離から、立っている場所の番号を返す。中央の床は-1、回廊は内側から0、1、…。回廊の間の隙間や外は一番近い回廊。
    /// </summary>
    /// <param name="radius">中心からの水平距離（m）</param>
    /// <returns>場所の番号</returns>
    internal int LaneAt(float radius) {

        if (radius <= CenterRadius) {

            return -1;

        }

        int nearest = 0;
        for (int index = 1; index < Lanes.Count; ++index) {

            if (MathF.Abs(radius - Lanes[index].Middle) < MathF.Abs(radius - Lanes[nearest].Middle)) {

                nearest = index;

            }

        }

        return nearest;

    }
    /// <summary>
    /// 値の範囲と、回廊が内側から外側へ重ならずに並んでいることを検証する。
    /// </summary>
    /// <param name="path">設定元のPath</param>
    public void Validate(string path) {

        SettingsValidation.Require(Center is { Length: 2 } && Center.All(float.IsFinite), $"{path}.center", "[x, z]を指定してください。");
        SettingsValidation.Number(CenterRadius, $"{path}.centerRadius", 0.0f, inclusiveMinimum: false);
        SettingsValidation.Require(Lanes is { Count: > 0 } && Lanes.All(lane => lane is not null), $"{path}.lanes", "回廊を1本以上指定してください。");
        SettingsValidation.Require(CalderaCastPosition is { Length: 3 } && CalderaCastPosition.All(float.IsFinite),
            path + ".calderaCastPosition", "遠方で隕石を呼ぶ座標を[x, y, z]で指定してください。");
        float previous = CenterRadius;
        for (int index = 0; index < Lanes.Count; ++index) {

            DragonLane lane = Lanes[index];
            string lanePath = $"{path}.lanes[{index}]";
            SettingsValidation.Number(lane.Inner, $"{lanePath}.inner", previous);
            SettingsValidation.Number(lane.Outer, $"{lanePath}.outer", lane.Inner, inclusiveMinimum: false);
            SettingsValidation.Finite(lane.Top, $"{lanePath}.top");
            SettingsValidation.Text(lane.Platform, $"{lanePath}.platform");
            previous = lane.Outer;

        }
        float castX = CalderaCastPosition[0] - Center[0];
        float castZ = CalderaCastPosition[2] - Center[1];
        SettingsValidation.Require(castX * castX + castZ * castZ > previous * previous,
            path + ".calderaCastPosition", "隕石を呼ぶ位置は、一番外の回廊より外側にしてください。");

    }

}
