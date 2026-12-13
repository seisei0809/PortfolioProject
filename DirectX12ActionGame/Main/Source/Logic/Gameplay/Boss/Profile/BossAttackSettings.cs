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
    /// Timeline型の攻撃で、段階の再生速度に掛ける倍率を指定する。
    /// </summary>
    public float TimelineSpeedScale { get; set; } = 1.0f;
    /// <summary>
    /// 攻撃を始められるPlayerとの距離の上限（m）を取得または設定する。これより遠い時は歩いて近づいてから始める。
    /// </summary>
    public float StartRange { get; set; }
    /// <summary>
    /// 攻撃の後の硬直の倍率を取得または設定する。大技ほど大きくして反撃の隙を作る。
    /// </summary>
    public float RecoveryScale { get; set; } = 1.0f;
    /// <summary>
    /// 開始してから同じ攻撃を再び選べるまでの秒数を取得または設定する。
    /// </summary>
    public float CooldownSeconds { get; set; }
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
    /// 攻撃を選べる・始められる、ボスの正面とPlayer方向の角度の下限（度）を取得または設定する。
    /// 横や後ろの相手だけを狙う攻撃（尾の回転など）に使う。既定の0は制限なし。
    /// </summary>
    public float MinStartAngle { get; set; }
    /// <summary>
    /// 接地した相手だけを狙う場合に、攻撃を置く床から許容する高さの差（m）を指定する。未指定なら相手の接地や高さで絞らない。
    /// </summary>
    public float? TargetFloorTolerance { get; set; }
    /// <summary>
    /// 自由に移動できる間だけ始められる攻撃かを取得または設定する。跳躍や突進のように移動が前提の攻撃をtrueにする。
    /// 位置を拘束されている間は選ばれず、準備や実行の途中で拘束されたら中断する。
    /// </summary>
    public bool RequiresFreeMovement { get; set; }
    /// <summary>
    /// ボス自身が大きく移動する攻撃かを取得または設定する。急降下や踏み込みのように動きで見せる攻撃をtrueにする。
    /// 拘束中は選ばないが、実行中に拘束されても中断はしない（一時停止して再開するかは攻撃ごとに決める）。
    /// </summary>
    public bool MovesBoss { get; set; }
    /// <summary>
    /// この攻撃を出せる姿勢の名前（飛ぶボスのground / airなど）を取得または設定する。空ならどの姿勢でも出せる。
    /// ボスの動き方（BossLocomotion.Stance）が空でない時は、姿勢が合う攻撃だけを選ぶ。
    /// </summary>
    public string Stance { get; set; } = string.Empty;
    /// <summary>
    /// 跳躍の設定を取得または設定する。type が leap の時だけ必要。
    /// </summary>
    public BossLeapSettings? Leap { get; set; }
    /// <summary>
    /// 端へ跳んで飛ぶ斬撃を放つ設定を取得または設定する。
    /// </summary>
    public BossFlyingSlashSettings? FlyingSlash { get; set; }
    /// <summary>
    /// 独自の動きを持つ攻撃が読む、その攻撃だけの設定JSONのPathを取得または設定する。使わない攻撃は空。
    /// </summary>
    public string Settings { get; set; } = string.Empty;
    /// <summary>
    /// 今の姿勢でこの攻撃を出せるかを返す。どちらかが空なら出せる。
    /// </summary>
    /// <param name="stance">ボスの今の姿勢の名前</param>
    /// <returns>出せるならtrue</returns>
    public bool AllowsStance(string stance) => Stance.Length == 0 || stance.Length == 0 || Stance == stance;
    /// <summary>
    /// 位置を拘束されている間も、その場で出せる攻撃かを返す。
    /// </summary>
    /// <returns>移動が前提でなく、ボス自身も移動しない攻撃ならtrue</returns>
    public bool UsableWhileHeld() => !RequiresFreeMovement && !MovesBoss;
    /// <summary>
    /// 今の距離と角度のまま攻撃を始められるかを返す。
    /// </summary>
    /// <param name="distance">Playerとの水平距離</param>
    /// <param name="angle">ボスの正面とPlayer方向の角度（度）</param>
    /// <returns>開始の距離と角度の範囲に入っていればtrue</returns>
    public bool CanStartAt(float distance, float angle) => distance <= StartRange && angle >= MinStartAngle && angle <= MaxStartAngle;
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
        SettingsValidation.Number(TimelineSpeedScale, $"{path}.timelineSpeedScale", 0.0f, inclusiveMinimum: false);
        SettingsValidation.Number(StartRange, $"{path}.startRange", 0.0f);
        SettingsValidation.Number(RecoveryScale, $"{path}.recoveryScale", 0.0f);
        SettingsValidation.Number(CooldownSeconds, $"{path}.cooldownSeconds", 0.0f);
        SettingsValidation.Number(MinRange, $"{path}.minRange", 0.0f);
        SettingsValidation.Number(MaxStartAngle, $"{path}.maxStartAngle", 0.0f, 180.0f);
        SettingsValidation.Number(MinStartAngle, $"{path}.minStartAngle", 0.0f, MaxStartAngle);
        if (TargetFloorTolerance is float tolerance) {

            SettingsValidation.Number(tolerance, $"{path}.targetFloorTolerance", 0.0f);

        }
        SettingsValidation.NotNull(Stance, $"{path}.stance", "姿勢で絞らない場合は空文字にしてください。");
        Leap?.Validate($"{path}.leap");
        FlyingSlash?.Validate($"{path}.flyingSlash");

    }

}
