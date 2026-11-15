namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 攻撃を選ぶ時の距離の区切りと、状況に応じた優先ルールの設定。
/// </summary>
public sealed class BossSelectionRules {

    /// <summary>
    /// 近距離とみなす上限の距離（m）を取得または設定する。
    /// </summary>
    public float NearDistance { get; set; }
    /// <summary>
    /// 遠距離とみなす下限の距離（m）を取得または設定する。
    /// </summary>
    public float FarDistance { get; set; }
    /// <summary>
    /// 同じ攻撃を連続して選べる最大回数を取得または設定する。
    /// </summary>
    public int MaxRepeat { get; set; } = 2;
    /// <summary>
    /// 優先して跳躍を選ぶ攻撃のIDを取得または設定する。
    /// </summary>
    public string LeapAttack { get; set; } = string.Empty;
    /// <summary>
    /// 近づくために歩いてよい最大の秒数を取得または設定する。これを超えたら間合いを詰める攻撃を出す。
    /// </summary>
    public float ApproachMaxSeconds { get; set; }
    /// <summary>
    /// Playerが遠距離に居続けたら、構えの残りを待たずに間合いを詰める攻撃を出すまでの秒数を取得または設定する。
    /// </summary>
    public float FarStaySeconds { get; set; }
    /// <summary>
    /// 間合いを詰める攻撃（跳躍・突進など）のIDを取得または設定する。遠距離では必ずこの中から選ぶ。
    /// </summary>
    public List<string> GapClosers { get; set; } = [];
    /// <summary>
    /// 攻撃をPlayerに当てられない時間がこの秒数を超えたら、近距離でなければ間合いを詰める攻撃を優先する。
    /// </summary>
    public float LeapNoHitSeconds { get; set; }
    /// <summary>
    /// 優先して踏みつけを選ぶ攻撃のIDを取得または設定する。
    /// </summary>
    public string StompAttack { get; set; } = string.Empty;
    /// <summary>
    /// 踏みつけ優先と判断するPlayerとの距離の上限（m）を取得または設定する。
    /// </summary>
    public float StompDistance { get; set; }
    /// <summary>
    /// 背後とみなす、ボスの正面とPlayer方向の角度の下限（度）を取得または設定する。
    /// </summary>
    public float StompBehindDegrees { get; set; }
    /// <summary>
    /// 足元や背後に張り付かれていると判断するまでの秒数を取得または設定する。
    /// </summary>
    public float StompHoldSeconds { get; set; }
    /// <summary>
    /// 直前に選んだ攻撃の重みに掛ける倍率（0から1）を取得または設定する。小さいほど同じ攻撃が続きにくい。
    /// </summary>
    public float RepeatWeightScale { get; set; } = 1.0f;
    /// <summary>
    /// 選んだ攻撃の開始の距離・角度へPlayerが入らないまま、この秒数を超えたら今の距離と角度で出せる攻撃を選び直す。
    /// 周りを回り続ける相手にも攻撃するために使う。0なら選び直さない。
    /// </summary>
    public float ReselectSeconds { get; set; }
    /// <summary>
    /// 値の範囲と参照を検証する。
    /// </summary>
    /// <param name="path">設定元のPath</param>
    /// <param name="attacks">定義済みの攻撃</param>
    public void Validate(string path, List<BossAttackSettings> attacks) {

        SettingsValidation.Number(NearDistance, $"{path}.nearDistance", 0.0f);
        SettingsValidation.Number(FarDistance, $"{path}.farDistance", NearDistance);
        SettingsValidation.Require(MaxRepeat >= 1, $"{path}.maxRepeat", "1以上を指定してください。");
        // 跳躍・踏みつけ・間合い詰めを使わないボスは空にする。指定した場合は登録済みの攻撃に限る。
        SettingsValidation.Require(LeapAttack is not null && (LeapAttack.Length == 0 || attacks.Any(attack => attack.Id == LeapAttack)),
            $"{path}.leapAttack", "登録済みの攻撃ID、または使わない場合は空文字を指定してください。");
        SettingsValidation.Require(StompAttack is not null && (StompAttack.Length == 0 || attacks.Any(attack => attack.Id == StompAttack)),
            $"{path}.stompAttack", "登録済みの攻撃ID、または使わない場合は空文字を指定してください。");
        SettingsValidation.Number(ApproachMaxSeconds, $"{path}.approachMaxSeconds", 0.0f, float.PositiveInfinity, inclusiveMinimum: false);
        SettingsValidation.Number(FarStaySeconds, $"{path}.farStaySeconds", 0.0f);
        SettingsValidation.Number(ReselectSeconds, $"{path}.reselectSeconds", 0.0f);
        SettingsValidation.Require(GapClosers is not null && GapClosers.All(id => attacks.Any(attack => attack.Id == id)),
            $"{path}.gapClosers", "登録済みの攻撃IDを指定してください。使わない場合は空の配列にします。");
        SettingsValidation.Number(LeapNoHitSeconds, $"{path}.leapNoHitSeconds", 0.0f);
        SettingsValidation.Number(StompDistance, $"{path}.stompDistance", 0.0f);
        SettingsValidation.Number(StompBehindDegrees, $"{path}.stompBehindDegrees", 0.0f, 180.0f);
        SettingsValidation.Number(StompHoldSeconds, $"{path}.stompHoldSeconds", 0.0f);
        SettingsValidation.Number(RepeatWeightScale, $"{path}.repeatWeightScale", 0.0f, 1.0f);

    }

}
