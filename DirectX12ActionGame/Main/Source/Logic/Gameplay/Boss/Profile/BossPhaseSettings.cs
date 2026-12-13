namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// HPゲージの1段階ぶんの設定。
/// </summary>
public sealed class BossPhaseSettings {

    /// <summary>
    /// 段階の識別名を取得または設定する。
    /// </summary>
    public string Id { get; set; } = string.Empty;
    /// <summary>
    /// 攻撃Timelineとアニメーションの再生速度の倍率を取得または設定する。怒り状態で大きくする。
    /// </summary>
    public float SpeedScale { get; set; } = 1.0f;
    /// <summary>
    /// 歩く速さ（m/s）を取得または設定する。
    /// </summary>
    public float WalkSpeed { get; set; }
    /// <summary>
    /// 攻撃の後に動かず構える秒数を取得または設定する。段階が進むほど短くする。
    /// </summary>
    public float RecoverySeconds { get; set; }
    /// <summary>
    /// この段階へ入る時の強化演出を取得または設定する。未指定なら強化カットインを挟まない。
    /// </summary>
    public BossPhaseEmpowerSettings? Empower { get; set; }
    /// <summary>
    /// 最後の判定後に残す振り抜き秒数を取得または設定する。未指定ならTimeline全体を再生する。
    /// </summary>
    public float? AttackTailSeconds { get; set; }
    /// <summary>
    /// 跳躍の直後に続ける攻撃のIDを取得または設定する。空なら追撃しない。
    /// </summary>
    public string LeapFollowUp { get; set; } = string.Empty;
    /// <summary>
    /// 跳躍の直後にもう一度跳躍する確率（0から1）を取得または設定する。
    /// </summary>
    public float LeapChainChance { get; set; }
    /// <summary>
    /// この段階の待機のClipを取得または設定する。空ならModelのidleClipを使う（剣を失った後の素手の構えなど）。
    /// </summary>
    public string IdleClip { get; set; } = string.Empty;
    /// <summary>
    /// この段階の歩きのClipを取得または設定する。空ならModelのwalkClipを使う。
    /// </summary>
    public string WalkClip { get; set; } = string.Empty;
    /// <summary>
    /// この段階のBreak中に繰り返すClipを取得または設定する。空ならModelのbreakLoopClipを使う。
    /// </summary>
    public string BreakLoopClip { get; set; } = string.Empty;
    /// <summary>
    /// この段階の小さな怯みのTimelineのPathを取得または設定する。空ならProfileのtimelines.hitReactを使う。
    /// </summary>
    public string HitReact { get; set; } = string.Empty;
    /// <summary>
    /// この段階のBreakで崩れるTimelineのPathを取得または設定する。空ならProfileのtimelines.breakDownを使う。
    /// </summary>
    public string BreakDown { get; set; } = string.Empty;
    /// <summary>
    /// この段階のBreakから立ち直るTimelineのPathを取得または設定する。空ならProfileのtimelines.getUpを使う。
    /// </summary>
    public string GetUp { get; set; } = string.Empty;
    /// <summary>
    /// 距離の帯ごとの攻撃の重み表を取得または設定する。
    /// </summary>
    public BossSelectionTable Table { get; set; } = new();
    /// <summary>
    /// 完了回数で行う技を取得または設定する。省略時は周期指定なし。
    /// </summary>
    public BossAttackCycleSettings? Cycle { get; set; }
    /// <summary>
    /// 値の範囲と参照を検証する。
    /// </summary>
    /// <param name="path">設定元のPath</param>
    /// <param name="attacks">定義済みの攻撃</param>
    public void Validate(string path, List<BossAttackSettings> attacks) {

        SettingsValidation.Text(Id, $"{path}.id");
        SettingsValidation.Number(SpeedScale, $"{path}.speedScale", 0.0f, float.PositiveInfinity, inclusiveMinimum: false);
        SettingsValidation.Number(WalkSpeed, $"{path}.walkSpeed", 0.0f);
        SettingsValidation.Number(RecoverySeconds, $"{path}.recoverySeconds", 0.0f);
        if (AttackTailSeconds is float tail) {

            SettingsValidation.Number(tail, $"{path}.attackTailSeconds", 0.0f);

        }

        Empower?.Validate($"{path}.empower");
        SettingsValidation.Number(LeapChainChance, $"{path}.leapChainChance", 0.0f, 1.0f);
        SettingsValidation.Require(LeapFollowUp is not null && (LeapFollowUp.Length == 0 || attacks.Any(attack => attack.Id == LeapFollowUp)),
            $"{path}.leapFollowUp", "空にするか、登録済みの攻撃IDを指定してください。");
        if (Table is null) {

            throw new InvalidDataException($"{path}.table: 選択の抽選表がありません。");

        }

        Table.Validate($"{path}.table", attacks);
        Cycle?.Validate($"{path}.cycle", attacks);
        foreach ((string value, string key) in new[] { (IdleClip, "idleClip"), (WalkClip, "walkClip"), (BreakLoopClip, "breakLoopClip"),
            (HitReact, "hitReact"), (BreakDown, "breakDown"), (GetUp, "getUp") }) {

            SettingsValidation.Require(value is not null, $"{path}.{key}", "空の文字列か、Clip名・TimelineのPathを指定してください。");

        }

    }

}
