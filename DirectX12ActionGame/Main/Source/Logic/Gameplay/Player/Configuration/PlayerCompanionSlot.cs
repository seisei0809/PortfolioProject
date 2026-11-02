using Seisei3DActionGame.Data;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 妖精の番号ごとに異なる待機位置と周回位相を定義する。
/// </summary>
public sealed class PlayerCompanionSlot : IValidatable {

    /// <summary>
    /// プレイヤーからの右・上・前のずれを取得または設定する。
    /// </summary>
    public float[] Offset { get; set; } = [];
    /// <summary>
    /// 一秒あたりの周回数を取得または設定する。
    /// </summary>
    public float Frequency { get; set; }
    /// <summary>
    /// 周回開始角度を度で取得または設定する。
    /// </summary>
    public float Phase { get; set; }

    /// <summary>
    /// 位置と周回値が有限かを検証する。
    /// </summary>
    /// <param name="path">設定の識別Path</param>
    public void Validate(string path) {

        SettingsValidation.Require(Offset is { Length: 3 } && Offset.All(float.IsFinite), path + ".offset", "XYZには有限値を指定してください。");
        SettingsValidation.Number(Frequency, path + ".frequency");
        SettingsValidation.Finite(Phase, path + ".phase");

    }

}
