namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 背後に広がった妖精を一定間隔で撃ち、曲線で相手へ集める設定。
/// </summary>
public sealed class DragonFinisherSwarmSettings {

    /// <summary>
    /// 発射を始める台本の合図名を取得または設定する。
    /// </summary>
    public string ReleaseMarker { get; set; } = string.Empty;
    /// <summary>
    /// 発射する妖精の総数を取得または設定する。
    /// </summary>
    public int Count { get; set; }
    /// <summary>
    /// 妖精を1体ずつ出す間隔を取得または設定する。
    /// </summary>
    public float Interval { get; set; }
    /// <summary>
    /// 1体が相手へ届く秒数を取得または設定する。
    /// </summary>
    public float FlightSeconds { get; set; }
    /// <summary>
    /// 妖精と軌跡を描くParticleのPathを取得または設定する。
    /// </summary>
    public string Effect { get; set; } = string.Empty;
    /// <summary>
    /// 命中時の妖精の火花のPathを取得または設定する。
    /// </summary>
    public string HitEffect { get; set; } = string.Empty;
    /// <summary>
    /// 命中の火花を保持する秒数を取得または設定する。
    /// </summary>
    public float HitSeconds { get; set; }
    /// <summary>
    /// 最初と最後の命中の火花の倍率を取得または設定する。
    /// </summary>
    public float[] HitScale { get; set; } = [1.0f, 1.0f];
    /// <summary>
    /// 最初と最後の命中で加える短い揺れの振幅を取得または設定する。
    /// </summary>
    public float[] HitShake { get; set; } = [0.0f, 0.0f];
    /// <summary>
    /// 妖精の描画倍率を取得または設定する。
    /// </summary>
    public float Scale { get; set; } = 1.0f;
    /// <summary>
    /// プレイヤーの足元から発射範囲の中心までの右・上・前のずれを取得または設定する。
    /// </summary>
    public float[] SourceOffset { get; set; } = [0.0f, 0.0f, 0.0f];
    /// <summary>
    /// 発射範囲の右・上・前の広がりを取得または設定する。
    /// </summary>
    public float[] SourceRadius { get; set; } = [0.0f, 0.0f, 0.0f];
    /// <summary>
    /// 相手の狙い位置の周囲へ命中を散らす半径を取得または設定する。
    /// </summary>
    public float TargetRadius { get; set; }
    /// <summary>
    /// 次の発射位置へ進む角度を取得または設定する。
    /// </summary>
    public float AngleStep { get; set; }
    /// <summary>
    /// 軌道を横へ膨らませる距離を取得または設定する。
    /// </summary>
    public float ArcSide { get; set; }
    /// <summary>
    /// 軌道を上へ膨らませる距離を取得または設定する。
    /// </summary>
    public float ArcUp { get; set; }

    /// <summary>
    /// 発射数・時間・Particle・座標の範囲を検証する。
    /// </summary>
    /// <param name="path">設定元のPath</param>
    public void Validate(string path) {

        SettingsValidation.Text(ReleaseMarker, path + ".releaseMarker");
        SettingsValidation.Require(Count > 0 && Count <= 512, path + ".count", "発射数は1〜512にしてください。");
        SettingsValidation.Number(Interval, path + ".interval", 0.0f, inclusiveMinimum: false);
        SettingsValidation.Number(FlightSeconds, path + ".flightSeconds", 0.0f, inclusiveMinimum: false);
        SettingsValidation.Number(HitSeconds, path + ".hitSeconds", 0.0f, inclusiveMinimum: false);
        SettingsValidation.Require(HitScale is { Length: 2 } && HitScale.All(value => float.IsFinite(value) && value > 0.0f),
            path + ".hitScale", "正の有限の倍率を2個指定してください。");
        SettingsValidation.Require(HitShake is { Length: 2 } && HitShake.All(value => float.IsFinite(value) && value >= 0.0f),
            path + ".hitShake", "0以上の有限の振幅を2個指定してください。");
        SettingsValidation.Number(Scale, path + ".scale", 0.0f, inclusiveMinimum: false);
        SettingsValidation.Number(AngleStep, path + ".angleStep", 0.0f, inclusiveMinimum: false);
        SettingsValidation.Number(TargetRadius, path + ".targetRadius", 0.0f);
        SettingsValidation.NotNull(Effect, path + ".effect", "妖精のParticleを指定してください。");
        SettingsValidation.NotNull(HitEffect, path + ".hitEffect", "命中のParticleを指定してください。");
        SettingsValidation.Number(ArcSide, path + ".arcSide", 0.0f);
        SettingsValidation.Number(ArcUp, path + ".arcUp", 0.0f);
        SettingsValidation.Require(Effect.EndsWith(".json", StringComparison.Ordinal) && HitEffect.EndsWith(".json", StringComparison.Ordinal),
            path, "妖精の飛行と命中にはParticleのJSONを指定してください。");
        SettingsValidation.Require(SourceOffset is { Length: 3 } && SourceOffset.All(float.IsFinite), path + ".sourceOffset", "有限の数値3個を指定してください。");
        SettingsValidation.Require(SourceRadius is { Length: 3 } && SourceRadius.All(value => float.IsFinite(value) && value >= 0.0f),
            path + ".sourceRadius", "0以上の有限の数値3個を指定してください。");

    }

}
