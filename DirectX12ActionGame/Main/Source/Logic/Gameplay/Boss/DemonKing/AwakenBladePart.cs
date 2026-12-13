using Seisei3DActionGame.Data;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 光の刃を形作る粒子の1つ。刃の軸（手から刃先への向き）を中心に、指定の角度だけ回して置く。
/// 同じ螺旋の粒子を角度をずらして重ねると、何本もの螺旋が絡み合う太い刃になる。
/// </summary>
public sealed class AwakenBladePart : IValidatable {

    /// <summary>
    /// 粒子のPathを取得または設定する。{Element}は属性名に置き換える。
    /// </summary>
    public string Effect { get; set; } = string.Empty;
    /// <summary>
    /// 刃の軸を中心に回す角度（度）を取得または設定する。
    /// </summary>
    public float Roll { get; set; }

    /// <summary>
    /// Pathと角度を確かめる。
    /// </summary>
    /// <param name="path">エラーに出す設定の場所</param>
    public void Validate(string path) {

        SettingsValidation.Text(Effect, path + ".effect");
        SettingsValidation.Number(Roll, path + ".roll", -360.0f, 360.0f);

    }

}
