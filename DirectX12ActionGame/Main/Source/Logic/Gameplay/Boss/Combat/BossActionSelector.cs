namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 次の攻撃を選ぶ。距離の帯と段階ごとの重み表から重み付きランダムで選び、同じ攻撃の連続を禁じ、
/// 遠い・長く当てられない時は跳躍を、背後や足元に張り付かれた時は踏みつけを優先する。
/// </summary>
internal sealed class BossActionSelector {

    /// <summary>
    /// 攻撃の重み表と選択の規則を持つボスの設定を保持する。
    /// </summary>
    private readonly BossProfile _profile;
    /// <summary>
    /// 乱数を保持する。
    /// </summary>
    private readonly Random _random;
    /// <summary>
    /// 動き方が決める、足場や相手の位置による候補条件を保持する。
    /// </summary>
    private readonly Predicate<BossAttackSettings>? _canSelect;
    /// <summary>
    /// 再使用を制限する攻撃のIDを保持する。更新時に検索用の配列を作り直さない。
    /// </summary>
    private readonly string[] _limitedAttacks;
    /// <summary>
    /// 各攻撃の再使用までの残り秒数を保持する。
    /// </summary>
    private readonly Dictionary<string, float> _cooldowns = [];
    /// <summary>
    /// 直近に選んだ攻撃のIDを新しい順に保持する。
    /// </summary>
    private readonly List<string> _history = [];
    /// <summary>
    /// 抽選履歴と独立した、完了回数による指定技を保持する。
    /// </summary>
    private readonly BossAttackCycle _cycle = new();
    /// <summary>
    /// 背後・足元に張り付かれ続けている秒数を保持する。
    /// </summary>
    private float _clingSeconds;
    /// <summary>
    /// 最後にPlayerへ攻撃を当ててからの秒数を保持する。
    /// </summary>
    private float _sinceHit;
    /// <summary>
    /// Playerが遠距離に居続けている秒数を保持する。
    /// </summary>
    private float _farSeconds;

    /// <summary>
    /// Playerが遠距離に居続けて、構えの残りを待たずに間合いを詰めるべきかを取得する。
    /// </summary>
    internal bool FarStayExceeded => _farSeconds >= _profile.Selection.FarStaySeconds;
    /// <summary>
    /// 間合いを詰める攻撃を持つかを取得する。持たないボスは歩いて（飛んで）近づくだけで攻撃の範囲へ入る。
    /// </summary>
    internal bool HasGapClosers => _profile.Selection.GapClosers.Count > 0;
    /// <summary>
    /// 選択に必要なProfileと乱数で初期化する。
    /// </summary>
    /// <param name="profile">ボスのProfile</param>
    /// <param name="random">乱数</param>
    /// <param name="canSelect">足場などによる候補条件。省略時は制限しない</param>
    internal BossActionSelector(BossProfile profile, Random random, Predicate<BossAttackSettings>? canSelect = null) {

        _profile = profile;
        _random = random;
        _canSelect = canSelect;
        _limitedAttacks = profile.Attacks.Where(attack => attack.CooldownSeconds > 0.0f).Select(attack => attack.Id).ToArray();
        foreach (string id in _limitedAttacks) {

            _cooldowns[id] = 0.0f;

        }

    }
    /// <summary>
    /// Playerとの位置関係を観測し、張り付きと当てられていない時間を数える。
    /// </summary>
    /// <param name="deltaSeconds">このFrameで進める秒数</param>
    /// <param name="distance">Playerとの水平距離</param>
    /// <param name="angleDegrees">ボスの正面とPlayer方向の角度（0から180度）</param>
    internal void Observe(float deltaSeconds, float distance, float angleDegrees) {

        BossSelectionRules rules = _profile.Selection;
        _sinceHit += deltaSeconds;
        foreach (string id in _limitedAttacks) {

            _cooldowns[id] = Math.Max(0.0f, _cooldowns[id] - deltaSeconds);

        }
        bool clinging = distance <= rules.StompDistance && angleDegrees >= rules.StompBehindDegrees;
        _clingSeconds = clinging ? _clingSeconds + deltaSeconds : 0.0f;
        _farSeconds = distance >= rules.FarDistance ? _farSeconds + deltaSeconds : 0.0f;

    }
    /// <summary>
    /// 攻撃がPlayerに当たったことを記録する。
    /// </summary>
    internal void NotifyHit() => _sinceHit = 0.0f;
    /// <summary>
    /// 実際に攻撃を開始した時点から再使用待ちを数える。
    /// </summary>
    /// <param name="attack">開始した攻撃</param>
    internal void NotifyStarted(BossAttackSettings attack) {

        if (attack.CooldownSeconds > 0.0f) {

            _cooldowns[attack.Id] = attack.CooldownSeconds;

        }

    }
    /// <summary>
    /// 足場や相手の位置による候補条件を満たすかを調べる。
    /// </summary>
    /// <param name="attack">候補の攻撃</param>
    /// <returns>候補に残せる場合はtrue</returns>
    internal bool CanSelect(BossAttackSettings attack) => _canSelect?.Invoke(attack) ?? true;
    /// <summary>
    /// 攻撃が再使用待ちでないかを調べる。
    /// </summary>
    /// <param name="id">攻撃ID</param>
    /// <returns>今開始できる場合はtrue</returns>
    internal bool CanStart(string id) => _cooldowns.GetValueOrDefault(id) <= 0.0f;
    /// <summary>
    /// 攻撃を最後まで完了したことを周期担当へ通知する。
    /// </summary>
    /// <param name="stage">現在の段階</param>
    /// <param name="attackId">完了した技</param>
    internal void NotifyCompleted(int stage, string attackId) => _cycle.Complete(stage, _profile.Phases[stage].Cycle, attackId);
    /// <summary>
    /// 抽選や追撃より先に行う指定技を取得する。
    /// </summary>
    /// <param name="stage">現在の段階</param>
    /// <returns>指定技。予約がなければnull</returns>
    internal BossAttackSettings? RequiredAttack(int stage) => _cycle.Pending(stage,
        _profile.Phases[stage].Cycle) is string id && CanStart(id) && CanSelect(_profile.GetAttack(id)) ? _profile.GetAttack(id) : null;
    /// <summary>
    /// 次の攻撃を選び、履歴に残す。
    /// </summary>
    /// <param name="stageIndex">現在の段階</param>
    /// <param name="distance">Playerとの水平距離</param>
    /// <param name="movementRestricted">位置を拘束されていて、自由に移動できないか。trueなら移動が前提の攻撃を選ばない</param>
    /// <param name="stance">ボスの今の姿勢の名前。空でなければ、姿勢が合う攻撃だけを選ぶ</param>
    /// <param name="angle">ボスの正面とPlayer方向の角度（度）。開始の最小角度（minStartAngle）に届かない攻撃は選ばない</param>
    /// <param name="fitNow">trueなら、今の距離と角度でそのまま始められる攻撃だけから選ぶ。候補がなければnull</param>
    /// <returns>選んだ攻撃。今の場所に候補がない場合はnull</returns>
    internal BossAttackSettings? Choose(int stageIndex, float distance, bool movementRestricted, string stance = "", float angle = 180.0f,
        bool fitNow = false) {

        if (RequiredAttack(stageIndex) is BossAttackSettings required && (!fitNow || required.CanStartAt(distance, angle))) {

            return required;

        }

        BossSelectionRules rules = _profile.Selection;
        BossPhaseSettings phase = _profile.Phases[stageIndex];
        if (FilterTable(stageIndex, distance, movementRestricted, stance, angle, fitNow) is not { } table) {

            return null;

        }
        BossDistanceBand band = BandOf(distance);

        string? picked = null;
        // 張り付かれたら踏みつけ、遠い・当てられない時は跳躍を、その段階の表に載っていて連続していなければ優先する。
        if (rules.StompAttack.Length > 0 && _clingSeconds >= rules.StompHoldSeconds && CanPrefer(phase, rules.StompAttack)) {

            picked = rules.StompAttack;
            _clingSeconds = 0.0f;

        }
        else if (!fitNow && HasGapClosers && !movementRestricted && (band == BossDistanceBand.Far || distance >= rules.NearDistance && _sinceHit >= rules.LeapNoHitSeconds)) {

            // 遠い時と、当てられない時間が長い時は、歩かずに間合いを詰める攻撃だけを選ぶ。拘束中は間合いを詰められないため選ばない。
            _sinceHit = 0.0f;
            return ChooseGapCloser(stageIndex, distance, false);

        }

        picked ??= PickWeighted(table, distance);
        if (picked is null) {

            return null;

        }
        Record(picked);
        return _profile.GetAttack(picked);

    }
    /// <summary>
    /// 間合いを詰める攻撃（跳躍・突進など）の中から、今の距離で選べるものを重み付きで選び、履歴に残す。
    /// </summary>
    /// <param name="stageIndex">現在の段階</param>
    /// <param name="distance">Playerとの水平距離</param>
    /// <param name="movementRestricted">位置を拘束されていて、自由に移動できないか。trueなら間合いを詰められないため、移動が前提でない攻撃から選ぶ</param>
    /// <returns>選んだ攻撃。今の場所に候補がない場合はnull</returns>
    internal BossAttackSettings? ChooseGapCloser(int stageIndex, float distance, bool movementRestricted) {

        BossSelectionRules rules = _profile.Selection;
        BossPhaseSettings phase = _profile.Phases[stageIndex];
        if (movementRestricted) {

            string? restrictedPick = PickWeighted(WithoutFreeMovementAttacks([], phase), distance);
            if (restrictedPick is null) {

                return null;

            }
            Record(restrictedPick);
            return _profile.GetAttack(restrictedPick);

        }

        // 段階の表に載っている間合い詰めだけを、表の中で一番大きい重みで候補にする。
        Dictionary<string, float> table = [];
        foreach (string id in rules.GapClosers) {

            float weight = new[] { phase.Table.Near, phase.Table.Mid, phase.Table.Far }.Select(t => t.GetValueOrDefault(id)).Max();
            if (weight > 0.0f) {

                table[id] = weight;

            }

        }

        if (table.Count == 0) {

            table[rules.GapClosers[0]] = 1.0f;

        }

        string? picked = PickWeighted(table, distance);
        if (picked is null) {

            return null;

        }
        Record(picked);
        return _profile.GetAttack(picked);

    }
    /// <summary>
    /// 跳躍の直後に続ける攻撃を選ぶ。連鎖の確率に当たれば再び跳躍、そうでなければ追撃の攻撃を距離が届く時だけ選ぶ。
    /// </summary>
    /// <param name="stageIndex">現在の段階</param>
    /// <param name="distance">Playerとの水平距離</param>
    /// <param name="movementRestricted">位置を拘束されていて、自由に移動できないか。trueなら連続の跳躍をしない</param>
    /// <returns>続ける攻撃。続けない場合はnull</returns>
    internal BossAttackSettings? ChooseAfterLeap(int stageIndex, float distance, bool movementRestricted) {

        BossPhaseSettings phase = _profile.Phases[stageIndex];
        if (_random.NextDouble() < phase.LeapChainChance && !movementRestricted && CanStart(_profile.Selection.LeapAttack) && CanSelect(_profile.GetAttack(_profile.Selection.LeapAttack))) {

            return _profile.GetAttack(_profile.Selection.LeapAttack);

        }

        if (phase.LeapFollowUp.Length == 0) {

            return null;

        }

        BossAttackSettings followUp = _profile.GetAttack(phase.LeapFollowUp);
        return distance <= followUp.StartRange && CanStart(followUp.Id) && CanSelect(followUp) ? followUp : null;

    }
    /// <summary>
    /// 履歴と観測を初期状態へ戻す。
    /// </summary>
    /// <summary>
    /// 今の状況で抽選に使う候補と重みを、選ばずに返す。開発用の表示に使い、記録や待ち時間は変えない。
    /// </summary>
    /// <param name="stageIndex">HPの段階</param>
    /// <param name="distance">相手までの距離</param>
    /// <param name="movementRestricted">拘束中ならtrue</param>
    /// <param name="stance">今の姿勢。無ければ空</param>
    /// <param name="angle">正面から相手への角度（度）</param>
    /// <returns>候補と重み、優先の理由</returns>
    internal BossSelectionPreview Preview(int stageIndex, float distance, bool movementRestricted, string stance, float angle) {

        BossSelectionRules rules = _profile.Selection;
        string reason = string.Empty;
        if (RequiredAttack(stageIndex) is BossAttackSettings required) {

            reason = $"周期の指定技: {required.Id}";

        }
        else if (rules.StompAttack.Length > 0 && _clingSeconds >= rules.StompHoldSeconds && CanPrefer(_profile.Phases[stageIndex], rules.StompAttack)) {

            reason = $"張り付き優先: {rules.StompAttack}";

        }
        else if (HasGapClosers && !movementRestricted && (BandOf(distance) == BossDistanceBand.Far
            || distance >= rules.NearDistance && _sinceHit >= rules.LeapNoHitSeconds)) {

            reason = "間合い詰めの技だけから選ぶ";

        }

        IReadOnlyList<KeyValuePair<string, float>> weights = FilterTable(stageIndex, distance, movementRestricted, stance, angle, fitNow: false)
            is { } table ? Weights(table, distance) : [];
        return new BossSelectionPreview(BandOf(distance), weights, reason, _history.ToArray(),
            _cooldowns.Where(pair => pair.Value > 0.0f).Select(pair => new KeyValuePair<string, float>(pair.Key, pair.Value)).ToArray(),
            _clingSeconds, _farSeconds, _sinceHit);

    }
    internal void Reset() {

        _cycle.Reset();
        _history.Clear();
        foreach (string id in _limitedAttacks) {

            _cooldowns[id] = 0.0f;

        }
        _clingSeconds = 0.0f;
        _sinceHit = 0.0f;
        _farSeconds = 0.0f;

    }
    /// <summary>
    /// 選んだ攻撃を履歴の先頭に残す。予約した初手も実行時に同じ履歴へ記録する。
    /// </summary>
    /// <param name="id">選んだ攻撃のID</param>
    internal void Record(string id) {

        _history.Insert(0, id);
        if (_history.Count > 8) {

            _history.RemoveAt(_history.Count - 1);

        }

    }

    /// <summary>
    /// 重み表から、今の姿勢で出せない攻撃を除く。残らない場合は、段階の全距離の表から姿勢が合う攻撃を集めて代わりにする。
    /// </summary>
    /// <param name="table">攻撃IDと重みの表</param>
    /// <param name="phase">現在の段階</param>
    /// <param name="stance">ボスの今の姿勢の名前</param>
    /// <returns>今の姿勢で出せる攻撃の表</returns>
    private Dictionary<string, float> WithStance(Dictionary<string, float> table, BossPhaseSettings phase, string stance) {

        Dictionary<string, float> allowed = table.Where(pair => _profile.GetAttack(pair.Key).AllowsStance(stance)).ToDictionary(pair => pair.Key,
            pair => pair.Value);
        if (allowed.Count > 0) {

            return allowed;

        }

        foreach (Dictionary<string, float> band in new[] { phase.Table.Near, phase.Table.Mid, phase.Table.Far }) {

            foreach ((string id, float weight) in band) {

                if (_profile.GetAttack(id).AllowsStance(stance)) {

                    allowed[id] = Math.Max(allowed.GetValueOrDefault(id), weight);

                }

            }

        }

        return allowed.Count > 0 ? allowed : table;

    }
    /// <summary>
    /// 重み表から、拘束中に出せない攻撃（移動が前提・ボス自身が移動する）を除く。
    /// 残らない場合は、段階の全距離の表から拘束中に出せる攻撃を集めて代わりにする。それも無ければ空の表を返す。
    /// </summary>
    /// <param name="table">攻撃IDと重みの表</param>
    /// <param name="phase">現在の段階</param>
    /// <returns>拘束中でも選べる攻撃の表</returns>
    private Dictionary<string, float> WithoutFreeMovementAttacks(Dictionary<string, float> table, BossPhaseSettings phase) {

        Dictionary<string, float> allowed = table.Where(pair => _profile.GetAttack(pair.Key).UsableWhileHeld()).ToDictionary(pair => pair.Key,
            pair => pair.Value);
        if (allowed.Count > 0) {

            return allowed;

        }

        foreach (Dictionary<string, float> band in new[] { phase.Table.Near, phase.Table.Mid, phase.Table.Far }) {

            foreach ((string id, float weight) in band) {

                if (_profile.GetAttack(id).UsableWhileHeld()) {

                    allowed[id] = Math.Max(allowed.GetValueOrDefault(id), weight);

                }

            }

        }

        return allowed;

    }
    /// <summary>
    /// 優先したい攻撃が、その段階で使えて、連続の上限に達していないかを調べる。
    /// </summary>
    /// <param name="phase">現在の段階</param>
    /// <param name="id">優先したい攻撃のID</param>
    /// <returns>優先できる場合はtrue</returns>
    private bool CanPrefer(BossPhaseSettings phase,
        string id) => (phase.Table.Near.ContainsKey(id) || phase.Table.Mid.ContainsKey(id) || phase.Table.Far.ContainsKey(id)) && CanStart(id) && CanSelect(_profile.GetAttack(id)) && !IsRepeatLimited(id);
    /// <summary>
    /// 同じ攻撃が上限まで連続しているかを調べる。
    /// </summary>
    /// <param name="id">調べる攻撃のID</param>
    /// <returns>連続の上限に達している場合はtrue</returns>
    private bool IsRepeatLimited(string id) {

        int repeat = 0;
        foreach (string past in _history) {

            if (past != id) {

                break;

            }

            ++repeat;

        }

        return repeat >= _profile.Selection.MaxRepeat;

    }
    /// <summary>
    /// 距離の帯を返す。
    /// </summary>
    /// <param name="distance">相手までの距離</param>
    /// <returns>近・中・遠の帯</returns>
    private BossDistanceBand BandOf(float distance) => distance < _profile.Selection.NearDistance ? BossDistanceBand.Near
        : distance >= _profile.Selection.FarDistance ? BossDistanceBand.Far : BossDistanceBand.Mid;
    /// <summary>
    /// 段階・距離の表から、拘束・姿勢・今すぐ始められるか・向きで候補を絞る。選び直しで何も残らなければnull。
    /// </summary>
    /// <param name="stageIndex">HPの段階</param>
    /// <param name="distance">相手までの距離</param>
    /// <param name="movementRestricted">拘束中ならtrue</param>
    /// <param name="stance">今の姿勢。無ければ空</param>
    /// <param name="angle">正面から相手への角度（度）</param>
    /// <param name="fitNow">今の距離と角度ですぐ始められる攻撃だけにするならtrue</param>
    /// <returns>攻撃IDと重みの表</returns>
    private Dictionary<string, float>? FilterTable(int stageIndex, float distance, bool movementRestricted, string stance, float angle, bool fitNow) {

        BossPhaseSettings phase = _profile.Phases[stageIndex];
        Dictionary<string, float> table = phase.Table.ForBand(BandOf(distance));
        if (movementRestricted) {

            table = WithoutFreeMovementAttacks(table, phase);

        }

        if (stance.Length > 0) {

            table = WithStance(table, phase, stance);

        }
        // 姿勢の補充で戻った攻撃も含め、拘束中はその場で出せる攻撃だけにする。何も残らなければ選ばずに待つ。
        if (movementRestricted) {

            table = table.Where(pair => _profile.GetAttack(pair.Key).UsableWhileHeld()).ToDictionary(pair => pair.Key, pair => pair.Value);

        }

        // 選び直しでは、今の距離と角度でそのまま始められる攻撃だけを残す。何も残らなければ選び直さない。
        if (fitNow) {

            table = table.Where(pair => _profile.GetAttack(pair.Key).CanStartAt(distance, angle)).ToDictionary(pair => pair.Key, pair => pair.Value);
            if (table.Count == 0) {

                return null;

            }

        }

        // 再使用待ちの攻撃は選ばない。選んだ後に待ち明けまで立ち止まるのを防ぐ。全部が待ち中なら選ばずに近づく。
        table = table.Where(pair => CanStart(pair.Key)).ToDictionary(pair => pair.Key, pair => pair.Value);
        if (table.Count == 0) {

            return null;

        }

        // 横や後ろの相手だけを狙う攻撃は、相手がその角度にいる時だけ選ぶ。全部外れる時は表をそのまま使う。
        Dictionary<string, float> facing = table.Where(pair => _profile.GetAttack(pair.Key).MinStartAngle <= angle).ToDictionary(pair => pair.Key, pair => pair.Value);
        return facing.Count > 0 ? facing : table;

    }
    /// <summary>
    /// 今の距離で選べる（MinRange以上）攻撃のうち、連続の上限に達していないものを残し、直前の攻撃の重みを下げた抽選の重みを返す。
    /// </summary>
    /// <param name="table">攻撃IDと重みの表</param>
    /// <param name="distance">Playerとの水平距離</param>
    /// <returns>攻撃IDと抽選の重み。候補が無ければ空</returns>
    private List<KeyValuePair<string, float>> Weights(Dictionary<string, float> table, float distance) {

        // 足場で使えない攻撃は、再使用待ちの代替候補へも戻さない。
        table = table.Where(pair => pair.Value > 0.0f && CanSelect(_profile.GetAttack(pair.Key)))
            .ToDictionary(pair => pair.Key, pair => pair.Value);
        if (table.Count == 0) {

            return [];

        }
        Dictionary<string, float> available = table.Where(pair => CanStart(pair.Key)).ToDictionary(pair => pair.Key, pair => pair.Value);
        // 全候補が待ち時間中なら一つ予約し、待機Stateで開始可能になるまで待つ。
        if (available.Count > 0) {

            table = available;

        }
        List<KeyValuePair<string, float>> reachable = table.Where(pair => pair.Value > 0.0f && _profile.GetAttack(pair.Key).MinRange <= distance).ToList();
        if (reachable.Count == 0) {

            reachable = table.Where(pair => pair.Value > 0.0f).ToList();

        }

        // 向きでは絞らない。前方を狙う攻撃は、待機側が素早く旋回してから始める。
        List<KeyValuePair<string, float>> candidates = reachable.Where(pair => !IsRepeatLimited(pair.Key)).ToList();
        if (candidates.Count == 0) {

            candidates = reachable;

        }

        // 直前に選んだ攻撃は重みを下げて、同じ攻撃が続きにくくする。
        string? last = _history.Count > 0 ? _history[0] : null;
        candidates = candidates.Select(pair => new KeyValuePair<string, float>(pair.Key,
            pair.Key == last ? pair.Value * _profile.Selection.RepeatWeightScale : pair.Value)).ToList();

        return candidates;

    }
    /// <summary>
    /// 候補の重みに比例して一つ選ぶ。
    /// </summary>
    /// <param name="table">攻撃IDと重み</param>
    /// <param name="distance">相手までの距離</param>
    /// <returns>選んだ攻撃ID。候補が無ければnull</returns>
    private string? PickWeighted(Dictionary<string, float> table, float distance) {

        List<KeyValuePair<string, float>> candidates = Weights(table, distance);
        if (candidates.Count == 0) {

            return null;

        }

        float total = candidates.Sum(pair => pair.Value);
        float roll = (float)_random.NextDouble() * total;
        foreach (KeyValuePair<string, float> pair in candidates) {

            roll -= pair.Value;
            if (roll <= 0.0f) {

                return pair.Key;

            }

        }

        return candidates[^1].Key;

    }

}
