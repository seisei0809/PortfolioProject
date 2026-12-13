using Seisei3DActionGame.Data;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 演出の台本で、決めた時刻にエフェクトを出す合図。Effekseer（.efkefc）と粒子（.json）のどちらも使える。
/// 位置は基準（anchor）からのずれで書き、followなら止めるまで基準へ付いて動く。
/// </summary>
public sealed class CinematicEffectCue : IValidatable {

    /// <summary>
    /// 出す時刻（演出の開始からの秒数）を取得または設定する。
    /// </summary>
    public float Time { get; set; }
    /// <summary>
    /// エフェクトのPathを取得または設定する。{Element}はプレイヤーの今の属性（Flash / Orb / Burn / Void）に置き換える。
    /// </summary>
    public string Effect { get; set; } = string.Empty;
    /// <summary>
    /// 再生に使う時間グループを取得または設定する。省略時は粒子の既定グループまたは持ち主のグループを使う。
    /// </summary>
    public string? TimeGroup { get; set; }
    /// <summary>
    /// 位置の基準を取得または設定する。種類ごとの意味はCinematicCueAnchorを参照。
    /// </summary>
    public CinematicCueAnchor Anchor { get; set; } = CinematicCueAnchor.World;
    /// <summary>
    /// 骨を基準にする時の骨の名前を取得または設定する。
    /// </summary>
    public string Bone { get; set; } = string.Empty;
    /// <summary>
    /// 基準からのずれ（右・上・正面。worldの時はX・Y・Z）を取得または設定する。
    /// </summary>
    public float[] Offset { get; set; } = [0.0f, 0.0f, 0.0f];
    /// <summary>
    /// 拡大率を取得または設定する。
    /// </summary>
    public float Scale { get; set; } = 1.0f;
    /// <summary>
    /// 同じ効果を重ねる各層の倍率を取得または設定する。空ならScaleの1層だけを使う。
    /// </summary>
    public List<float> Layers { get; set; } = [];
    /// <summary>
    /// 層ごとに加える回転角を取得または設定する。同じ粒の並びが重ならないようにする。
    /// </summary>
    public float[] LayerRotationStep { get; set; } = [0.0f, 0.0f, 0.0f];
    /// <summary>
    /// 出した後も基準へ付いて動くかを取得または設定する。
    /// </summary>
    public bool Follow { get; set; }
    /// <summary>
    /// 止める時刻を取得または設定する。0なら自然に終わるまで（演出の終わりでは止める）。
    /// </summary>
    public float Stop { get; set; }

    /// <summary>
    /// 値を検証する。
    /// </summary>
    /// <param name="path">設定元のPath</param>
    public void Validate(string path) {

        SettingsValidation.Number(Time, path + ".time", 0.0f);
        SettingsValidation.Text(Effect, path + ".effect");
        if (TimeGroup is not null) {

            SettingsValidation.Text(TimeGroup, path + ".timeGroup");

        }
        SettingsValidation.Require(Effect.EndsWith(".efkefc", StringComparison.OrdinalIgnoreCase) || Effect.EndsWith(".json", StringComparison.OrdinalIgnoreCase),
            path + ".effect", ".efkefcか粒子の.jsonを指定してください。");
        SettingsValidation.Require(Enum.IsDefined(Anchor), path + ".anchor",
            "world / frame / center / dragon / dragonAim / dragonBone / player / playerAim / playerBoneのどれかを指定してください。");
        SettingsValidation.Require(Anchor is not (CinematicCueAnchor.DragonBone or CinematicCueAnchor.PlayerBone) || Bone.Length > 0, path + ".bone", "骨の名前を指定してください。");
        SettingsValidation.Require(Offset is { Length: 3 } && Offset.All(float.IsFinite), path + ".offset", "有限の数値を3個指定してください。");
        SettingsValidation.Number(Scale, path + ".scale", 0.0f, inclusiveMinimum: false);
        SettingsValidation.Require(Layers is not null && Layers.Count <= 32 && Layers.All(value => float.IsFinite(value) && value > 0.0f),
            path + ".layers", "正の有限の倍率を32層以内で指定してください。");
        SettingsValidation.Require(LayerRotationStep is { Length: 3 } && LayerRotationStep.All(float.IsFinite),
            path + ".layerRotationStep", "有限の回転角3個を指定してください。");
        SettingsValidation.Require(Stop == 0.0f || Stop > Time, path + ".stop", "0か、出す時刻より後を指定してください。");

    }

}

/// <summary>
/// 演出の台本で、決めた時刻に音を鳴らす合図。
/// </summary>
public sealed class CinematicSoundCue : IValidatable {

    /// <summary>
    /// 鳴らす時刻を取得または設定する。
    /// </summary>
    public float Time { get; set; }
    /// <summary>
    /// 音の識別子を取得または設定する。
    /// </summary>
    public string Cue { get; set; } = string.Empty;
    /// <summary>
    /// 鳴らす位置の基準を取得または設定する。骨の基準は使えない。
    /// </summary>
    public CinematicCueAnchor Anchor { get; set; } = CinematicCueAnchor.DragonAim;
    /// <summary>
    /// 音を止める台本時刻を取得または設定する。0なら単発の自然な終了を使う。
    /// </summary>
    public float Stop { get; set; }
    /// <summary>
    /// 停止の直前に音量を線形で下げる秒数を取得または設定する。
    /// </summary>
    public float FadeOutSeconds { get; set; }
    /// <summary>
    /// この時刻でBGMを切り替えるかを取得または設定する。
    /// </summary>
    public bool Music { get; set; }
    /// <summary>
    /// 消音解除と同時に鳴らす単発の効果音かを取得または設定する。
    /// </summary>
    public bool RecoveryAccent { get; set; }

    /// <summary>
    /// 値を検証する。
    /// </summary>
    /// <param name="path">設定元のPath</param>
    public void Validate(string path) {

        SettingsValidation.Number(Time, path + ".time", 0.0f);
        SettingsValidation.Text(Cue, path + ".cue");
        SettingsValidation.Number(Stop, path + ".stop", 0.0f);
        SettingsValidation.Number(FadeOutSeconds, path + ".fadeOutSeconds", 0.0f);
        SettingsValidation.Require(Stop == 0.0f ? FadeOutSeconds == 0.0f : !Music && Stop > Time && FadeOutSeconds <= Stop - Time,
            path, "効果音の終了は開始より後に置き、フェードはその区間内で指定してください。");
        SettingsValidation.Require(!RecoveryAccent || !Music && Stop == 0.0f, path,
            "消音解除時の強調は単発の効果音だけに指定できます。");
        SettingsValidation.Require(Enum.IsDefined(Anchor) && Anchor is not (CinematicCueAnchor.DragonBone or CinematicCueAnchor.PlayerBone), path + ".anchor",
            "world / frame / center / dragon / dragonAim / player / playerAimのどれかを指定してください。");

    }

}

/// <summary>
/// 演出の台本で、決めた時刻にプレイヤーの表情を切り替える合図。
/// </summary>
public sealed class CinematicExpressionCue : IValidatable {

    /// <summary>
    /// 切り替える時刻を取得または設定する。
    /// </summary>
    public float Time { get; set; }
    /// <summary>
    /// 表情の名前を取得または設定する。空なら通常の表情へ戻す。
    /// </summary>
    public string Expression { get; set; } = string.Empty;

    /// <summary>
    /// 値を検証する。
    /// </summary>
    /// <param name="path">設定元のPath</param>
    public void Validate(string path) {

        SettingsValidation.Number(Time, path + ".time", 0.0f);
        SettingsValidation.NotNull(Expression, path + ".expression", "通常へ戻す場合は空文字にしてください。");

    }

}

/// <summary>
/// 演出の台本で、コード側の処理を行う時刻に付ける名前。
/// </summary>
public sealed class CinematicMarker : IValidatable {

    /// <summary>
    /// 合図の時刻を取得または設定する。
    /// </summary>
    public float Time { get; set; }
    /// <summary>
    /// 合図の名前を取得または設定する。
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// 値を検証する。
    /// </summary>
    /// <param name="path">設定元のPath</param>
    public void Validate(string path) {

        SettingsValidation.Number(Time, path + ".time", 0.0f);
        SettingsValidation.Text(Name, path + ".name");

    }

}

/// <summary>
/// 演出の台本で、周りを暗くしてプレイヤーだけを浮かび上がらせる区間。
/// </summary>
public sealed class CinematicSpotlightCue : IValidatable {

    /// <summary>
    /// 暗くし始める時刻を取得または設定する。
    /// </summary>
    public float Start { get; set; }
    /// <summary>
    /// 明るさを戻し始める時刻を取得または設定する。
    /// </summary>
    public float End { get; set; }

    /// <summary>
    /// 値を検証する。
    /// </summary>
    /// <param name="path">設定元のPath</param>
    public void Validate(string path) {

        SettingsValidation.Number(Start, path + ".start", 0.0f);
        SettingsValidation.Require(End > Start, path + ".end", "終わりは始まりより後にしてください。");

    }

}
