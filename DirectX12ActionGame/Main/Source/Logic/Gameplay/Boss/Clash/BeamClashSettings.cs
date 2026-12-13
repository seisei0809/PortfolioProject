using Seisei3DActionGame.Assets;
using Seisei3DActionGame.Data;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// ボスの最後のQTE（光線の押し合い）の設定。連打のゲージ、導入の台本、押し合いの間のカメラ、
/// 火の息と妖精の光線の見た目、負けた時の罰を持つ。連打の入力方式は共通の入力（IQteInputSettings）が読む。
/// </summary>
public sealed class BeamClashSettings : IValidatable, IQteInputSettings {

    /// <summary>
    /// 入力方式のtypeを取得または設定する。
    /// </summary>
    public string InputType { get; set; } = "mash";
    /// <summary>
    /// 開始時のゲージを取得または設定する。
    /// </summary>
    public float StartGauge { get; set; }
    /// <summary>
    /// 押していない間に毎秒減るゲージ量を取得または設定する。
    /// </summary>
    public float DrainPerSecond { get; set; }
    /// <summary>
    /// 負けるたびに減る量へ掛ける倍率を取得または設定する。
    /// </summary>
    public float DrainScalePerFailure { get; set; }
    /// <summary>
    /// 毎秒減るゲージ量の下限を取得または設定する。
    /// </summary>
    public float DrainMinimumPerSecond { get; set; }
    /// <summary>
    /// 1回押すごとに増えるゲージ量を取得または設定する。
    /// </summary>
    public float PressGain { get; set; }
    /// <summary>
    /// 押し合いが始まってから入力を数え始めるまでの猶予（秒）を取得または設定する。
    /// </summary>
    public float IntroSeconds { get; set; }
    /// <summary>
    /// 押した時の演出の強さが1から0へ減る速さ（毎秒）を取得または設定する。
    /// </summary>
    public float PulseDecayPerSecond { get; set; }
    /// <summary>
    /// 最後の区切りで残すHPを取得または設定する。
    /// </summary>
    public float FinalHealth { get; set; }
    /// <summary>
    /// 導入（叫んで上がり、口に光を溜める）の台本のPathを取得または設定する。
    /// </summary>
    public string Intro { get; set; } = string.Empty;
    /// <summary>
    /// 押し合いの間に繰り返すカメラのショットの台本のPathを取得または設定する。
    /// </summary>
    public string Loop { get; set; } = string.Empty;
    /// <summary>
    /// 押し合いの間のボスのClip名を取得または設定する。
    /// </summary>
    public string BossClip { get; set; } = string.Empty;
    /// <summary>
    /// 押し合いの間のプレイヤーのClip名を取得または設定する。
    /// </summary>
    public string PlayerClip { get; set; } = string.Empty;
    /// <summary>
    /// 口の骨の名前を取得または設定する。
    /// </summary>
    public string MouthBone { get; set; } = string.Empty;
    /// <summary>
    /// 口の骨からのずれ（右・上・前）を取得または設定する。
    /// </summary>
    public float[] MouthOffset { get; set; } = [0.0f, 0.0f, 0.0f];
    /// <summary>
    /// プレイヤーの手の骨の名前を取得または設定する。
    /// </summary>
    public string HandBone { get; set; } = string.Empty;
    /// <summary>
    /// 手の骨からのずれ（右・上・前）を取得または設定する。
    /// </summary>
    public float[] HandOffset { get; set; } = [0.0f, 0.0f, 0.0f];
    /// <summary>
    /// 火の息の流れの1粒のEffekseerエフェクトのPathを取得または設定する。
    /// </summary>
    public string FireEffect { get; set; } = string.Empty;
    /// <summary>
    /// 火の息の1粒の拡大率を取得または設定する。
    /// </summary>
    public float FireScale { get; set; } = 1.0f;
    /// <summary>
    /// 火の息を1粒流す間隔（秒）を取得または設定する。
    /// </summary>
    public float FireInterval { get; set; }
    /// <summary>
    /// 火の息が流れる速さ（m/秒）を取得または設定する。
    /// </summary>
    public float FireSpeed { get; set; }
    /// <summary>
    /// 口元で燃え続けるEffekseerエフェクトのPathを取得または設定する。
    /// </summary>
    public string MouthEffect { get; set; } = string.Empty;
    /// <summary>
    /// 妖精の光線の1粒の粒子のPathを取得または設定する。{Element}はプレイヤーの属性に置き換える。
    /// </summary>
    public string FairyEffect { get; set; } = string.Empty;
    /// <summary>
    /// 妖精の光線の1粒の拡大率を取得または設定する。
    /// </summary>
    public float FairyScale { get; set; } = 1.0f;
    /// <summary>
    /// 妖精を1体流す間隔（秒）を取得または設定する。
    /// </summary>
    public float FairyInterval { get; set; }
    /// <summary>
    /// 妖精が流れる速さ（m/秒）を取得または設定する。
    /// </summary>
    public float FairySpeed { get; set; }
    /// <summary>
    /// 手元に集まり続ける妖精の粒子のPathを取得または設定する。{Element}はプレイヤーの属性に置き換える。
    /// </summary>
    public string HandEffect { get; set; } = string.Empty;
    /// <summary>
    /// ぶつかる点のEffekseerエフェクトのPathを取得または設定する。
    /// </summary>
    public string ContactEffect { get; set; } = string.Empty;
    /// <summary>
    /// ぶつかる点のエフェクトの拡大率を取得または設定する。
    /// </summary>
    public float ContactScale { get; set; } = 1.0f;
    /// <summary>
    /// ゲージが0の時の、手から口までのぶつかる点の割合を取得または設定する。
    /// </summary>
    public float ContactAtLose { get; set; }
    /// <summary>
    /// ゲージが1の時の、手から口までのぶつかる点の割合を取得または設定する。
    /// </summary>
    public float ContactAtWin { get; set; }
    /// <summary>
    /// 押した時にカメラへ足す揺れ（m）を取得または設定する。
    /// </summary>
    public float PressShake { get; set; }
    /// <summary>
    /// 押し合いの間ずっと掛けるカメラの揺れ（m）を取得または設定する。
    /// </summary>
    public float HoldShake { get; set; }
    /// <summary>
    /// 押し合いが始まった瞬間にぶつかる点で鳴らす音のIDを取得または設定する。空文字なら鳴らさない。
    /// </summary>
    public string ClashSound { get; set; } = string.Empty;
    /// <summary>
    /// 押し合いの間、一定の間隔でぶつかる点から鳴らす音のIDを取得または設定する。空文字なら鳴らさない。
    /// </summary>
    public string BeatSound { get; set; } = string.Empty;
    /// <summary>
    /// 押し合いの間の音を鳴らす間隔（秒）を取得または設定する。
    /// </summary>
    public float BeatSeconds { get; set; }
    /// <summary>
    /// 押し勝った瞬間の爆発の音のIDを取得または設定する。空文字なら鳴らさない。
    /// </summary>
    public string WinSound { get; set; } = string.Empty;
    /// <summary>
    /// 押し負けた瞬間の爆発の音のIDを取得または設定する。空文字なら鳴らさない。
    /// </summary>
    public string LoseSound { get; set; } = string.Empty;
    /// <summary>
    /// 負けた時のダメージのキーを取得または設定する。
    /// </summary>
    public string LoseDamageKey { get; set; } = string.Empty;
    /// <summary>
    /// 負けた時にプレイヤーを押す強さを取得または設定する。
    /// </summary>
    public float LoseKnockback { get; set; }
    /// <summary>
    /// 押し負けて炎を受けた時に止める秒数を取得または設定する。
    /// </summary>
    public float LoseHitStop { get; set; }
    /// <summary>
    /// 決着の爆発のEffekseerエフェクトのPathを取得または設定する。
    /// </summary>
    public string BlastEffect { get; set; } = string.Empty;
    /// <summary>
    /// 押し勝った瞬間の口元の爆発倍率を取得または設定する。反動の姿勢を隠さない大きさにする。
    /// </summary>
    public float WinBlastScale { get; set; }
    /// <summary>
    /// 負けた時にボスが取り戻すHPの、最大HPに対する割合を取得または設定する。
    /// </summary>
    public float RecoverRatio { get; set; }
    /// <summary>
    /// 負けた後、戦闘へ戻るまでの秒数を取得または設定する。
    /// </summary>
    public float LoseSeconds { get; set; }

    /// <summary>
    /// Pack内PathのJSONを読み、値を検証する。
    /// </summary>
    /// <param name="assets">Pack内のAssetの取得口</param>
    /// <param name="path">Packから読むAssetの相対Path</param>
    /// <returns>検証済みの設定</returns>
    public static BeamClashSettings Load(AssetManager assets, string path) {

        SettingsValidation.Text(path, "DragonBeamClash.settings");
        BeamClashSettings settings = DataSerializer.Load<BeamClashSettings>(assets, path);
        settings.Validate(path);
        return settings;

    }
    /// <summary>
    /// 値の範囲を検証する。
    /// </summary>
    /// <param name="path">設定元のPath</param>
    public void Validate(string path) {

        QteInputRegistry.Validate(this, path + ".inputType");
        SettingsValidation.Number(StartGauge, path + ".startGauge", 0.0f, 1.0f, inclusiveMinimum: false, inclusiveMaximum: false);
        SettingsValidation.Number(DrainPerSecond, path + ".drainPerSecond", 0.0f);
        SettingsValidation.Number(DrainScalePerFailure, path + ".drainScalePerFailure", 0.0f, 1.0f);
        SettingsValidation.Number(DrainMinimumPerSecond, path + ".drainMinimumPerSecond", 0.0f);
        SettingsValidation.Number(PressGain, path + ".pressGain", 0.0f, inclusiveMinimum: false);
        SettingsValidation.Number(IntroSeconds, path + ".introSeconds", 0.0f);
        SettingsValidation.Number(PulseDecayPerSecond, path + ".pulseDecayPerSecond", 0.0f);
        SettingsValidation.Number(FinalHealth, path + ".finalHealth", 0.0f, inclusiveMinimum: false);
        SettingsValidation.Text(Intro, path + ".intro");
        SettingsValidation.Text(Loop, path + ".loop");
        SettingsValidation.Text(BossClip, path + ".bossClip");
        SettingsValidation.Text(PlayerClip, path + ".playerClip");
        SettingsValidation.Text(MouthBone, path + ".mouthBone");
        SettingsValidation.Text(HandBone, path + ".handBone");
        SettingsValidation.Require(MouthOffset is { Length: 3 } && MouthOffset.All(float.IsFinite), path + ".mouthOffset", "有限の数値を3個指定してください。");
        SettingsValidation.Require(HandOffset is { Length: 3 } && HandOffset.All(float.IsFinite), path + ".handOffset", "有限の数値を3個指定してください。");
        SettingsValidation.Text(FireEffect, path + ".fireEffect");
        SettingsValidation.Number(FireScale, path + ".fireScale", 0.0f, inclusiveMinimum: false);
        SettingsValidation.Number(FireInterval, path + ".fireInterval", 0.0f, inclusiveMinimum: false);
        SettingsValidation.Number(FireSpeed, path + ".fireSpeed", 0.0f, inclusiveMinimum: false);
        SettingsValidation.Text(MouthEffect, path + ".mouthEffect");
        SettingsValidation.Text(FairyEffect, path + ".fairyEffect");
        SettingsValidation.Number(FairyScale, path + ".fairyScale", 0.0f, inclusiveMinimum: false);
        SettingsValidation.Number(FairyInterval, path + ".fairyInterval", 0.0f, inclusiveMinimum: false);
        SettingsValidation.Number(FairySpeed, path + ".fairySpeed", 0.0f, inclusiveMinimum: false);
        SettingsValidation.Text(HandEffect, path + ".handEffect");
        SettingsValidation.Text(ContactEffect, path + ".contactEffect");
        SettingsValidation.Number(ContactScale, path + ".contactScale", 0.0f, inclusiveMinimum: false);
        SettingsValidation.Number(ContactAtLose, path + ".contactAtLose", 0.0f, 1.0f);
        SettingsValidation.Number(ContactAtWin, path + ".contactAtWin", ContactAtLose, 1.0f);
        SettingsValidation.Number(PressShake, path + ".pressShake", 0.0f);
        SettingsValidation.Number(HoldShake, path + ".holdShake", 0.0f);
        SettingsValidation.Require(ClashSound is not null && BeatSound is not null && WinSound is not null && LoseSound is not null,
            path + ".clashSound", "音のIDはnullにせず、鳴らさない場合は空文字を指定してください。");
        SettingsValidation.Require(string.IsNullOrEmpty(BeatSound) || float.IsFinite(BeatSeconds) && BeatSeconds > 0.0f,
            path + ".beatSeconds", "beatSoundを指定する場合は、0より大きい有限の秒数を指定してください。");
        SettingsValidation.Text(LoseDamageKey, path + ".loseDamageKey");
        SettingsValidation.Number(LoseKnockback, path + ".loseKnockback", 0.0f);
        SettingsValidation.Number(LoseHitStop, path + ".loseHitStop", 0.0f);
        SettingsValidation.Text(BlastEffect, path + ".blastEffect");
        SettingsValidation.Number(WinBlastScale, path + ".winBlastScale", 0.0f, inclusiveMinimum: false);
        SettingsValidation.Number(RecoverRatio, path + ".recoverRatio", 0.0f, 1.0f);
        SettingsValidation.Number(LoseSeconds, path + ".loseSeconds", 0.0f);

    }

}
