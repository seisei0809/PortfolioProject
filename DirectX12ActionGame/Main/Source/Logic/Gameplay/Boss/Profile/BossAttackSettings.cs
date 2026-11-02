namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// ボスの攻撃1種類ぶんの設定。typeで攻撃の実装を選び、Timeline JSONに予兆・判定・演出を書く。
/// </summary>
public sealed class BossAttackSettings {

    /// <summary>
    /// 攻撃IDを取得または設定する。行動の重み表や追撃の指定がこのIDで参照する。
    /// </summary>
    public string Id { get; set; } = string.Empty;
    /// <summary>
    /// この攻撃の予告・範囲補助表示を切り替える。未指定ならareas.defaultAttacksの既定を使う。
    /// </summary>
    public bool? ShowAreaIndicators { get; set; }
    /// <summary>
    /// 判定のareaIndicatorIdごとの表示指定を保持する。攻撃全体がOFFなら個別指定も表示しない。
    /// </summary>
    public Dictionary<string, bool> AreaIndicators { get; set; } = new(StringComparer.Ordinal);
    /// <summary>
    /// 攻撃の実装を選ぶ種類を取得または設定する。BossAttackRegistryに登録された名前。
    /// </summary>
    public string Type { get; set; } = string.Empty;
    /// <summary>
    /// 攻撃Timelineの Pack内Pathを取得または設定する。
    /// </summary>
    public string Timeline { get; set; } = string.Empty;
    /// <summary>
    /// 攻撃を始められるPlayerとの距離の上限（m）を取得または設定する。これより遠い時は歩いて近づいてから始める。
    /// </summary>
    public float StartRange { get; set; }
    /// <summary>
    /// 攻撃の後の硬直の倍率を取得または設定する。大技ほど大きくして反撃の隙を作る。
    /// </summary>
    public float RecoveryScale { get; set; } = 1.0f;
    /// <summary>
    /// この攻撃を選べる、Playerとの距離の下限（m）を取得または設定する。近すぎる相手へ突進や跳躍を出さないために使う。
    /// </summary>
    public float MinRange { get; set; }
    /// <summary>
    /// 攻撃を始められる、ボスの正面とPlayer方向の角度の上限（度）を取得または設定する。
    /// 前方を狙う攻撃は小さく、円形の攻撃は既定の180（制限なし）にする。角度の外にいる間は、先に旋回してから始める。
    /// </summary>
    public float MaxStartAngle { get; set; } = 180.0f;
    /// <summary>
    /// 自由に移動できる間だけ始められる攻撃かを取得または設定する。跳躍や突進のように移動が前提の攻撃をtrueにする。
    /// 位置を拘束されている間は選ばれず、準備や実行の途中で拘束されたら中断する。
    /// </summary>
    public bool RequiresFreeMovement { get; set; }
    /// <summary>
    /// 跳躍の設定を取得または設定する。type が leap の時だけ必要。
    /// </summary>
    public BossLeapSettings? Leap { get; set; }
    /// <summary>
    /// 端へ跳んで飛ぶ斬撃を放つ設定を取得または設定する。
    /// </summary>
    public BossFlyingSlashSettings? FlyingSlash { get; set; }
    /// <summary>
    /// この攻撃が読み込むTimelineのPathをすべて返す。
    /// </summary>
    /// <returns>Timelineの Pack内Path</returns>
    public IEnumerable<string> TimelinePaths() {

        yield return Timeline;
        if (Leap is not null) {

            yield return Leap.SlamTimeline;

        }
        if (FlyingSlash is not null) {

            yield return FlyingSlash.WindupTimeline;

        }

    }
    /// <summary>
    /// 値の範囲と種類ごとの必須項目を検証する。
    /// </summary>
    /// <param name="path">設定元のPath</param>
    public void Validate(string path) {

        SettingsValidation.Text(Id, $"{path}.id");
        SettingsValidation.NotNull(AreaIndicators, $"{path}.areaIndicators", "範囲表示の設定にはnullを指定できません。");
        foreach (string id in AreaIndicators.Keys) {

            SettingsValidation.Text(id, $"{path}.areaIndicators key");

        }
        BossAttackRegistry.Validate(this, path);
        SettingsValidation.Text(Timeline, $"{path}.timeline");
        SettingsValidation.Number(StartRange, $"{path}.startRange", 0.0f);
        SettingsValidation.Number(RecoveryScale, $"{path}.recoveryScale", 0.0f);
        SettingsValidation.Number(MinRange, $"{path}.minRange", 0.0f);
        SettingsValidation.Number(MaxStartAngle, $"{path}.maxStartAngle", 0.0f, 180.0f);
        Leap?.Validate($"{path}.leap");
        FlyingSlash?.Validate($"{path}.flyingSlash");

    }

}
