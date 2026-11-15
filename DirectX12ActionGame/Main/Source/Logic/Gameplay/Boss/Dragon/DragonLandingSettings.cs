using Seisei3DActionGame.Data;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 着地後の攻撃回数、足踏み旋回、小跳びと離陸の条件・Clip・時間を定義する。
/// </summary>
public sealed class DragonLandingSettings : IValidatable {

    /// <summary>
    /// ホバーを終えた時に中央へ降りる確率（0〜1）を取得または設定する。
    /// </summary>
    public float Chance { get; set; }
    /// <summary>
    /// 着地と地上移動で、回廊の縁や欠け目から離す距離（m）を取得または設定する。
    /// </summary>
    public float EdgeMargin { get; set; }
    /// <summary>
    /// 前に飛び立ってから、次に降りられるまでに最低限はさむホバーの回数を取得または設定する。
    /// </summary>
    public int MinimumHovers { get; set; }
    /// <summary>
    /// 降りる位置の、ステージの中心からの水平距離の上限（m）を取得または設定する。プレイヤーの方へ寄せるが、この半径の外へは出ない。
    /// 地上で歩く範囲の上限にも使う。
    /// </summary>
    public float Radius { get; set; }
    /// <summary>
    /// 着地のClip名を取得または設定する。Clipの始めは床の立ち位置からlandDrop上にいる姿勢で、Clipの中で床まで下りる。
    /// </summary>
    public string LandClip { get; set; } = string.Empty;
    /// <summary>
    /// 着地のClipの始めの高さ（モデルの単位）を取得または設定する。Clipに作り込んだ高さと同じ値にし、ボスの拡大率を掛けてWorldの高さにする。この高さまで飛び移ってから着地を始める。
    /// </summary>
    public float LandDrop { get; set; }
    /// <summary>
    /// 着地のClipの長さ（秒）を取得または設定する。
    /// </summary>
    public float LandSeconds { get; set; }
    /// <summary>
    /// 着地のClipで足が床に着く時刻（秒）を取得または設定する。土煙と音を出す。
    /// </summary>
    public float TouchdownTime { get; set; }
    /// <summary>
    /// 中央の床の上面の高さ（m）を取得または設定する。
    /// </summary>
    public float FloorHeight { get; set; }
    /// <summary>
    /// 地上の姿勢で足が床に付くよう、論理位置を床から上げる高さ（モデルの単位）を取得または設定する。モデルの原点が胴の中ほどにあるため。ボスの拡大率を掛けてWorldの高さにする。
    /// </summary>
    public float StandHeight { get; set; }
    /// <summary>
    /// 降りる間と飛び立つ間にプレイヤーの方へ向き直る速さ（度/秒）を取得または設定する。足が床に着いている間は回らない。
    /// </summary>
    public float TurnSpeed { get; set; }
    /// <summary>
    /// 跳びのClip名を取得または設定する。始めと終わりは地上の立ち姿で、間に羽ばたいて体が浮く。
    /// </summary>
    public string HopClip { get; set; } = string.Empty;
    /// <summary>
    /// 跳びのClipの長さ（秒）を取得または設定する。
    /// </summary>
    public float HopSeconds { get; set; }
    /// <summary>
    /// 跳びのClipで足が床を離れる時刻（秒）を取得または設定する。
    /// </summary>
    public float HopLiftTime { get; set; }
    /// <summary>
    /// 跳びのClipで足が床に着く時刻（秒）を取得または設定する。離れてから着くまでの間だけ向きと位置を変える。
    /// </summary>
    public float HopTouchTime { get; set; }
    /// <summary>
    /// 1回の跳びで向きを変える角度の上限（度）を取得または設定する。
    /// </summary>
    public float HopMaxTurn { get; set; }
    /// <summary>
    /// プレイヤーがこの距離（m）より遠ければ、跳んで近づく。
    /// </summary>
    public float HopReach { get; set; }
    /// <summary>
    /// 1回の跳びで近づく距離の上限（m）を取得または設定する。
    /// </summary>
    public float HopDistance { get; set; }
    /// <summary>
    /// 地上で出す攻撃の回数の下限を取得または設定する。
    /// </summary>
    public int MinimumAttacks { get; set; }
    /// <summary>
    /// 地上で出す攻撃の回数の上限を取得または設定する。
    /// </summary>
    public int MaximumAttacks { get; set; }
    /// <summary>
    /// 地上に留まる秒数の上限を取得または設定する。攻撃の回数に届かなくても、この秒数で飛び立つ。
    /// </summary>
    public float MaximumSeconds { get; set; }
    /// <summary>
    /// 地上で攻撃を始めないまま待つ長さの上限（秒）を取得または設定する。プレイヤーが届かない所にいる時などに、これを過ぎたら飛び立つ。
    /// </summary>
    public float IdleSeconds { get; set; }
    /// <summary>
    /// 飛び立つClipの長さ（秒）を取得または設定する。Clipの終わりで体は床の立ち位置からlandDropの高さにいる。
    /// </summary>
    public float TakeOffSeconds { get; set; }
    /// <summary>
    /// 地上で立ち止まっている間のClip名を取得または設定する。
    /// </summary>
    public string IdleClip { get; set; } = string.Empty;
    /// <summary>
    /// 飛び立つClip名を取得または設定する。始めは地上の立ち姿、終わりはlandDropの高さで羽ばたくホバーの姿勢。
    /// </summary>
    public string TakeOffClip { get; set; } = string.Empty;
    /// <summary>
    /// 床へ着いた時に足元で出すEffekseerエフェクトのPathを取得または設定する。空なら出さない。
    /// </summary>
    public string TouchdownEffect { get; set; } = string.Empty;
    /// <summary>
    /// 床へ着いた時のエフェクトの拡大率を取得または設定する。
    /// </summary>
    public float TouchdownEffectScale { get; set; } = 1.0f;
    /// <summary>
    /// 床へ着いた時の音の識別子を取得または設定する。空なら鳴らさない。
    /// </summary>
    public string TouchdownSound { get; set; } = string.Empty;
    /// <summary>
    /// 左へ90度向き直るClip名を取得または設定する。Clip内の足踏みと胴体の回転を使い、論理の正面を同じ曲線で進める。
    /// </summary>
    public string TurnLeftClip { get; set; } = string.Empty;
    /// <summary>
    /// 右へ90度向き直るClip名を取得または設定する。
    /// </summary>
    public string TurnRightClip { get; set; } = string.Empty;
    /// <summary>
    /// 180度向き直るClip名を取得または設定する（左回り）。
    /// </summary>
    public string Turn180Clip { get; set; } = string.Empty;
    /// <summary>
    /// 90度の向き直りの長さ（秒）を取得または設定する。Clipの長さと同じにする。
    /// </summary>
    public float TurnSeconds { get; set; }
    /// <summary>
    /// 180度の向き直りの長さ（秒）を取得または設定する。Clipの長さと同じにする。
    /// </summary>
    public float Turn180Seconds { get; set; }
    /// <summary>
    /// 真後ろ付近で直前の旋回側を維持する角度幅（度）を取得または設定する。
    /// </summary>
    public float TurnHysteresis { get; set; }
    /// <summary>
    /// 足踏みせずそのまま攻撃する角度差の上限（度）を取得または設定する。固定90度Clipの往復を防ぐため45度以上にする。
    /// </summary>
    public float TurnTolerance { get; set; }
    /// <summary>
    /// 向き直りClipの冒頭で、胴体が回り始めるまでの秒数を取得または設定する。
    /// </summary>
    public float TurnLeadSeconds { get; set; }
    /// <summary>
    /// 向き直りClipの終わりで、胴体が回り終わっている秒数を取得または設定する。
    /// </summary>
    public float TurnTailSeconds { get; set; }
    /// <summary>
    /// 向き直りClipの回転中心に使われた、待機姿勢の胴体原点の前後差（モデル単位）を取得または設定する。
    /// </summary>
    public float TurnPivotOffset { get; set; }
    /// <summary>
    /// 体を一回転させる攻撃のIDを取得または設定する。使わない場合は空文字。
    /// </summary>
    public string SpinAttack { get; set; } = string.Empty;
    /// <summary>
    /// その攻撃のClipが回る向き（足踏みの回転方向と同じ符号、1か-1）を取得または設定する。
    /// </summary>
    public float SpinSide { get; set; } = 1.0f;
    /// <summary>
    /// 逆向きの足踏みを終えてから、その攻撃を選ばない秒数を取得または設定する。
    /// 足踏みの直後に逆へ一回転すると、体が足踏みの前の向きへ戻って見えるため。
    /// </summary>
    public float SpinAfterTurnSeconds { get; set; }

    /// <summary>
    /// 値の範囲を検証する。
    /// </summary>
    /// <param name="path">設定元のPath</param>
    public void Validate(string path) {

        SettingsValidation.Number(EdgeMargin, path + ".edgeMargin", 0.0f, inclusiveMinimum: false);
        SettingsValidation.Number(Chance, path + ".chance", 0.0f, 1.0f);
        SettingsValidation.Require(MinimumHovers >= 0, path + ".minimumHovers", "0以上を指定してください。");
        SettingsValidation.Number(Radius, path + ".radius", 0.0f, inclusiveMinimum: false);
        SettingsValidation.Text(LandClip, path + ".landClip");
        SettingsValidation.Number(LandDrop, path + ".landDrop", 0.0f);
        SettingsValidation.Number(LandSeconds, path + ".landSeconds", 0.0f, inclusiveMinimum: false);
        SettingsValidation.Number(TouchdownTime, path + ".touchdownTime", 0.0f, LandSeconds);
        SettingsValidation.Finite(FloorHeight, path + ".floorHeight");
        SettingsValidation.Number(StandHeight, path + ".standHeight", 0.0f);
        SettingsValidation.Number(TurnSpeed, path + ".turnSpeed", 0.0f, inclusiveMinimum: false);
        SettingsValidation.Text(HopClip, path + ".hopClip");
        SettingsValidation.Number(HopSeconds, path + ".hopSeconds", 0.0f, inclusiveMinimum: false);
        SettingsValidation.Number(HopLiftTime, path + ".hopLiftTime", 0.0f, HopSeconds);
        SettingsValidation.Number(HopTouchTime, path + ".hopTouchTime", HopLiftTime, HopSeconds, inclusiveMinimum: false);
        SettingsValidation.Number(HopMaxTurn, path + ".hopMaxTurn", 0.0f, 180.0f, inclusiveMinimum: false);
        SettingsValidation.Number(HopReach, path + ".hopReach", 0.0f);
        SettingsValidation.Number(HopDistance, path + ".hopDistance", 0.0f);
        SettingsValidation.Require(MinimumAttacks >= 1, path + ".minimumAttacks", "1以上を指定してください。");
        SettingsValidation.Require(MaximumAttacks >= MinimumAttacks, path + ".maximumAttacks", "minimumAttacks以上を指定してください。");
        SettingsValidation.Number(MaximumSeconds, path + ".maximumSeconds", 0.0f, inclusiveMinimum: false);
        SettingsValidation.Number(IdleSeconds, path + ".idleSeconds", 0.0f, inclusiveMinimum: false);
        SettingsValidation.Number(TakeOffSeconds, path + ".takeOffSeconds", 0.0f, inclusiveMinimum: false);
        SettingsValidation.Text(IdleClip, path + ".idleClip");
        SettingsValidation.Text(TakeOffClip, path + ".takeOffClip");
        SettingsValidation.NotNull(TouchdownEffect, path + ".touchdownEffect", "使わない場合は空文字にしてください。");
        SettingsValidation.Number(TouchdownEffectScale, path + ".touchdownEffectScale", 0.0f, inclusiveMinimum: false);
        SettingsValidation.NotNull(TouchdownSound, path + ".touchdownSound", "使わない場合は空文字にしてください。");
        SettingsValidation.Text(TurnLeftClip, path + ".turnLeftClip");
        SettingsValidation.Text(TurnRightClip, path + ".turnRightClip");
        SettingsValidation.Text(Turn180Clip, path + ".turn180Clip");
        SettingsValidation.Number(TurnSeconds, path + ".turnSeconds", 0.0f, inclusiveMinimum: false);
        SettingsValidation.Number(Turn180Seconds, path + ".turn180Seconds", 0.0f, inclusiveMinimum: false);
        SettingsValidation.Number(TurnHysteresis, path + ".turnHysteresis", 0.0f, 90.0f);
        SettingsValidation.Number(TurnTolerance, path + ".turnTolerance", 45.0f, 90.0f, inclusiveMaximum: false);
        SettingsValidation.Number(TurnLeadSeconds, path + ".turnLeadSeconds", 0.0f);
        SettingsValidation.Number(TurnTailSeconds, path + ".turnTailSeconds", 0.0f);
        SettingsValidation.Number(TurnPivotOffset, path + ".turnPivotOffset", 0.0f);
        SettingsValidation.NotNull(SpinAttack, path + ".spinAttack", "使わない場合は空文字にしてください。");
        SettingsValidation.Require(MathF.Abs(SpinSide) == 1.0f, path + ".spinSide", "1か-1を指定してください。");
        SettingsValidation.Number(SpinAfterTurnSeconds, path + ".spinAfterTurnSeconds", 0.0f);
        SettingsValidation.Require(TurnLeadSeconds + TurnTailSeconds < MathF.Min(TurnSeconds, Turn180Seconds),
            path + ".turnLeadSeconds", "回り始めと終わりの保持時間の合計は、向き直りClipの長さより短くしてください。");

    }

}
