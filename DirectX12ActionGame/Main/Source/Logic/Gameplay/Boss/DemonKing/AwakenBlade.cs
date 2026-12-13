using System.Numerics;
using Seisei3DActionGame.Framework;
using Seisei3DActionGame.Native;
using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 覚醒したプレイヤーの光の刃。左右のトリガーの同時押し（キーボードはV）で、手から妖精の光の刃を伸ばして斜めに振り下ろし、
/// 画面の切れ目に重なった敵を、距離を問わず斬る。一閃の後はゲージが時間で溜まり、満タンでまた振れる。
/// 第2形態が所有し、覚醒の演出の中（演出が操作を持つ）と戦闘中（ここが操作を一時的に止める）の両方から使う。
/// </summary>
internal sealed class AwakenBlade : IDisposable {

    /// <summary>
    /// トリガーを押したとみなす深さを保持する。
    /// </summary>
    private const float TriggerPress = 0.6f;

    /// <summary>
    /// 斬る相手の第2形態を保持する。
    /// </summary>
    private readonly DemonGodBossController _god;
    /// <summary>
    /// 設定を保持する。
    /// </summary>
    private readonly AwakenBladeSettings _settings;
    /// <summary>
    /// 入力を読むActionの組を保持する。
    /// </summary>
    private readonly InputActionMap _map;
    /// <summary>
    /// 前のFrameに同時押しだったかを保持する。押した瞬間だけを拾う。
    /// </summary>
    private bool _held;
    /// <summary>
    /// 光の刃の粒子（本体と芯）を保持する。出していなければ空。
    /// </summary>
    private readonly List<NativeParticleEffect> _blade = [];
    /// <summary>
    /// 一閃を始めてからの秒数を保持する。振っていなければ負。
    /// </summary>
    private float _elapsed = -1.0f;
    /// <summary>
    /// 戦闘中に命中してから操作を戻すまでの終了時刻を保持する。
    /// </summary>
    private float _recoverAt;
    /// <summary>
    /// 今の一閃を演出が持っているかを保持する。演出の時は操作を止めない。
    /// </summary>
    private bool _scripted;
    /// <summary>
    /// 今の一閃でダメージを与えたかを保持する。
    /// </summary>
    private bool _hit;
    /// <summary>
    /// 今の一閃で振り切って白黒の画面効果を出したかを保持する。
    /// </summary>
    private bool _swung;
    /// <summary>
    /// 戦闘中の一閃で、画面が切れた瞬間に切れ目へ重なっていた敵を保持する。
    /// </summary>
    private readonly List<Character> _cut = [];
    /// <summary>
    /// 空中で構えた位置を、一閃が終わるまで固定する。
    /// </summary>
    private PositionHold? _airHold;
    /// <summary>
    /// ゲージが満タンの間、プレイヤーの周りを飛ぶ妖精の粒子を保持する。出していなければnull。
    /// </summary>
    private NativeParticleEffect? _ready;
    /// <summary>
    /// 満タンの妖精を出した時の属性を保持する。属性を変えたら色を合わせて出し直す。
    /// </summary>
    private string _readyElement = string.Empty;

    /// <summary>
    /// ゲージの溜まり具合（0〜1）を取得する。
    /// </summary>
    internal float Gauge { get; private set; }
    /// <summary>
    /// 一閃の途中かを取得する。
    /// </summary>
    internal bool Striking => _elapsed >= 0.0f;
    /// <summary>
    /// 戦闘中の一閃がプレイヤーの操作を持っているかを取得する。
    /// </summary>
    internal bool BattleStriking => Striking && !_scripted;
    /// <summary>
    /// 今の一閃で斬り終えたかを取得する。
    /// </summary>
    internal bool HitLanded => _hit;
    /// <summary>
    /// 一閃を振れるかを取得する。
    /// </summary>
    internal bool Ready => Gauge >= 1.0f && !Striking;

    /// <summary>
    /// 相手・設定・入力を受け取る。
    /// </summary>
    /// <param name="god">斬る相手の第2形態</param>
    /// <param name="settings">設定</param>
    /// <param name="input">入力</param>
    internal AwakenBlade(DemonGodBossController god, AwakenBladeSettings settings, Input input) {

        _god = god;
        _settings = settings;
        _map = input.GetActionMap("UI");

    }

    /// <summary>
    /// 刃を消す。
    /// </summary>
    public void Dispose() {

        End();
        StopBlade();
        ShowReady(false);

    }

    /// <summary>
    /// 押した瞬間かを調べる。左右のトリガーの同時押し、またはキーボードのキー。
    /// </summary>
    /// <returns>押した瞬間ならtrue</returns>
    internal bool ReadPressed() {

        bool triggers = _map.GetAction("AwakenBladeLeft").ReadFloat() >= TriggerPress && _map.GetAction("AwakenBladeRight").ReadFloat() >= TriggerPress;
        bool pressed = triggers && !_held;
        _held = triggers;
        // 演出を飛ばした押し方のまま、直後の案内で一閃が出ないよう、早送り中の押下は数えない。
        if (_god.CinematicSkip.Skipping) {

            return false;

        }
        return pressed || _map.GetAction("AwakenBlade").WasPressedThisFrame();

    }
    /// <summary>
    /// 操作の案内の表記を返す。ゲームパッドは左右のトリガー、キーボードはキー。
    /// </summary>
    /// <param name="input">入力</param>
    /// <returns>表記</returns>
    internal static string Label(Input input) => input.SelectedGamepad is { Connected: true }
        ? InputLabels.For(input, "AwakenBladeLeft") + "\n+\n" + InputLabels.For(input, "AwakenBladeRight")
        : InputLabels.For(input, "AwakenBlade");
    /// <summary>
    /// ゲージを満タンにする。
    /// </summary>
    internal void Fill() => Gauge = 1.0f;
    /// <summary>
    /// ゲージを空にし、刃を消して振るのをやめる。再戦で使う。
    /// </summary>
    internal void Reset() {

        End();
        Gauge = 0.0f;
        _held = false;
        _elapsed = -1.0f;
        _god.PlayerActionLock = false;
        StopBlade();
        ShowReady(false);

    }
    /// <summary>
    /// 一閃を始める。演出の中なら操作は演出に任せ、戦闘中なら操作を止めて相手へ向かせる。
    /// </summary>
    /// <param name="scripted">演出の中から使うならtrue</param>
    internal void Begin(bool scripted) {

        Gauge = 0.0f;
        _elapsed = 0.0f;
        _scripted = scripted;
        _hit = false;
        _swung = false;
        PlayerController player = _god.Player;
        if (!scripted) {

            // 戦闘中の一閃は演出にしない（黒帯もHUDの非表示もない）。振っている間は無敵。
            bool airborne = !player.Motor.IsGrounded;
            _god.PlayerActionLock = true;
            player.ExternallyInvulnerable = true;
            player.SetControlLocked(true, preserveAirborne: airborne);
            player.SetCinematicPose(true);
            if (airborne) {

                _airHold = player.Motor.HoldPosition();
                player.SetAirPlatform(true);

            }

            // ロックオン中は相手へ、していなければカメラの向いている方へ向いて振る（勝手にボスの方を向かない）。
            LockOnTarget? locked = player.LockOnTarget is { IsTargetable: true } target ? target : null;
            PlayerCameraRig? camera = _god.CameraRig;
            if (locked is null) {

                camera?.HoldView(this);

            }
            Vector3 toward = locked is not null ? locked.Character.Position - player.Position : camera?.Forward ?? player.Forward;
            player.Motor.FaceImmediately(GameMath.FlatDirection(toward, 1.0e-3f, player.Forward));
            player.PlayPose(_settings.StanceClip);
            if (_settings.StanceSound.Length > 0) {

                _god.Sounds?.Play(_settings.StanceSound, player.AimPoint);

            }

        }

        ShowBlade();

    }
    /// <summary>
    /// 斬らずに、手から光の刃を伸ばした見た目だけを出す。結末の連続斬りの演出で使う。
    /// </summary>
    internal void ShowBlade() {

        StopBlade();
        PlayerController player = _god.Player;
        string element = BossCinematicPlayer.ElementName(player.Element);
        foreach (AwakenBladePart part in _settings.BladeParts) {

            _blade.Add(_god.CreateCinematicParticle(part.Effect.Replace("{Element}", element, StringComparison.Ordinal), player.AimPoint));

        }

    }
    /// <summary>
    /// 見た目だけの光の刃を消す。
    /// </summary>
    internal void HideBlade() => StopBlade();
    /// <summary>
    /// 一閃を進め、ゲージを溜める。覚醒していなければ何もしない。
    /// </summary>
    /// <param name="deltaSeconds">経過秒数</param>
    /// <param name="recharge">ゲージを溜めるか。演出（QTEなど）の間はfalseにして溜めない</param>
    internal void Tick(float deltaSeconds, bool recharge) {

        if (!Striking) {

            if (!recharge) {

                return;

            }

            bool wasReady = Ready;
            Gauge = Math.Min(1.0f, Gauge + deltaSeconds / _settings.RechargeSeconds);
            if (!wasReady && Ready && _settings.ReadySound.Length > 0) {

                _god.Sounds?.Play(_settings.ReadySound, _god.Player.AimPoint);

            }
            return;

        }

        if (_scripted) {

            return;

        }

        float before = _elapsed;
        _elapsed += deltaSeconds;
        PlayerController player = _god.Player;
        // 戦闘中は構えの後、腕をゆっくり掲げ（斬るClipの前半を遅く再生）、そこから等速で一気に振り下ろす。
        float raiseEnd = _settings.StanceSeconds + _settings.RaiseSeconds;
        if (before < _settings.StanceSeconds && _elapsed >= _settings.StanceSeconds) {

            player.PlayPose(_settings.SlashClip, speed: _settings.RaiseSpeed);

        }

        if (before < raiseEnd && _elapsed >= raiseEnd) {

            player.SetPoseSpeed(1.0f);

        }

        // 振り切った所で白黒と斬撃の波を出し、白黒が終わる瞬間にダメージを与える。
        float swingAt = _settings.SwingSeconds;
        if (!_swung && _elapsed >= swingAt) {

            Swing();

        }

        if (_swung && !_hit && _god.World?.IsStopped(_settings.TimeStopLayer) != true) {

            Strike(player);
            _recoverAt = _elapsed + _settings.RecoverSeconds;

        }

        if (_hit && _elapsed >= _recoverAt) {

            End();

        }

    }
    /// <summary>
    /// 演出の時間停止と同じ台本の時刻で白黒を表示し、次の合図でダメージを与える。
    /// </summary>
    /// <param name="swing">振り切った合図を通過したか</param>
    /// <param name="hit">白黒が明ける合図を通過したか</param>
    internal void AdvanceScriptedStrike(bool swing, bool hit) {

        if (!_scripted || !Striking) {

            return;

        }

        if (swing) {

            Swing();

        }

        if (hit) {

            Strike(_god.Player);

        }

    }
    /// <summary>
    /// 満タンを知らせる妖精をプレイヤーの周りに出すか切り替える。
    /// </summary>
    /// <param name="shown">出すならtrue</param>
    internal void ShowReady(bool shown) {

        string element = shown ? BossCinematicPlayer.ElementName(_god.Player.Element) : string.Empty;
        if (_ready is not null && (!shown || element != _readyElement)) {

            _ready.Dispose();
            _ready = null;

        }

        if (shown && _ready is null) {

            _readyElement = element;
            _ready = _god.CreateCinematicParticle(_settings.ReadyEffect.Replace("{Element}", element, StringComparison.Ordinal), ReadyPosition());

        }

    }
    /// <summary>
    /// 描画の前に、刃を手の位置と向きへ合わせ、満タンの妖精をプレイヤーへ追従させる。
    /// </summary>
    internal void LateUpdate() {

        if (_ready is not null) {

            Vector3 at = ReadyPosition();
            _ready.SetPosition(at.X, at.Y, at.Z);

        }

        if (_blade.Count == 0 || !TryGetHand(out Vector3 hand, out Vector3 direction)) {

            return;

        }

        Vector3 rotation = RotationOf(direction);
        // 部品ごとに刃の軸を中心に回し、螺旋を角度をずらして絡ませる。
        for (int index = 0; index < _blade.Count && index < _settings.BladeParts.Count; ++index) {

            _blade[index].SetPosition(hand.X, hand.Y, hand.Z);
            _blade[index].SetRotation(new Vector3(rotation.X, rotation.Y, _settings.BladeParts[index].Roll));

        }

    }
    /// <summary>
    /// 一閃を終え、戦闘中に借りた操作・空中足場・視点を戻す。
    /// </summary>
    internal void End() {

        if (!Striking) {

            return;

        }

        _elapsed = -1.0f;
        StopBlade();
        _god.Sounds?.EndFocus(this);
        if (!_scripted) {

            PlayerController player = _god.Player;
            if (_airHold is { } hold) {

                hold.Dispose();
                _airHold = null;
                player.SetAirPlatform(false);

            }
            _god.CameraRig?.ReleaseHeldView(this);
            player.SetCinematicPose(false);
            player.SetControlLocked(false);
            player.ExternallyInvulnerable = false;
            _god.PlayerActionLock = false;

        }

    }

    /// <summary>
    /// 一閃の時間停止の残り（元の速さへ戻る途中）を終える。次の演出の頭を遅くしないために使う。
    /// </summary>
    internal void ReleaseTimeStop() => _god.World?.Release(_settings.TimeStopLayer);

    /// <summary>
    /// 振り切る：白黒の画面効果を出す。ダメージはこの画面効果が終わる時（Strike）に与える。
    /// </summary>
    private void Swing() {

        _swung = true;
        float holdSeconds = _settings.TimeStopTiming.HoldSeconds;
        // 切れ目は画面の中央を通る。戦闘中でロックオンしていれば、その相手を通す。
        LockOnTarget? locked = !_scripted && _god.Player.LockOnTarget is { IsTargetable: true } target ? target : null;
        _god.ScreenEffects?.Play(_settings.ScreenEffect, locked?.Character.GameObject, holdSeconds > 0.0f ? holdSeconds : null);
        _cut.Clear();
        if (!_scripted && _god.CameraRig?.ViewCamera is { } camera) {

            _cut.AddRange(_god.Scene.GetComponents<Character>().Where(enemy => enemy.IsAlive && enemy.Team != _god.Player.Team && OnScreenCut(camera, locked, enemy)));

        }
        // 初回の演出では、台本が同じ時間停止を登録する。
        if (!_scripted) {

            _god.World?.StopGroups(_settings.TimeStopLayer, _settings.TimeStopTiming, _settings.TimeStopExemptGroups);
            _settings.TimeStopTiming.PlaySound(_god, this);

        }

    }
    /// <summary>
    /// 斬る：画面の切れ目に重なっていた敵（演出の中では神へ向けた線の上の敵）すべてへダメージを与え、当たった所にとてつもない衝撃波を出す。
    /// </summary>
    /// <param name="player">プレイヤー</param>
    private void Strike(PlayerController player) {

        _hit = true;
        if (_settings.Sound.Length > 0) {

            _god.Sounds?.PlayRecoveryAccent(_settings.Sound, _god.AimPoint);

        }
        // 戦闘中の一閃が当たった瞬間に画面を揺らし、コントローラーを震わせる（演出の中の一閃は台本の揺れを使う）。
        if (!_scripted) {

            _god.CameraRig?.Play(new CameraTimelineEvent { Duration = _settings.HitShakeSeconds, Shake = _settings.HitShake, Rumble = _settings.HitRumble });

        }
        // 覚醒の演出の中では神は被弾を受け付けない設定になっているので、この一閃の間だけ受け付ける。
        bool restoreInvulnerability = _scripted && _god.ScriptedInvulnerable;
        if (restoreInvulnerability) {

            _god.ScriptedInvulnerable = false;

        }
        Vector3 origin = player.AimPoint;
        Vector3 line = GameMath.FlatDirection(_god.AimPoint - origin, 1.0e-3f, player.Forward);
        foreach (Character target in _god.Scene.GetComponents<Character>()) {

            if (!target.IsAlive || target.Team == player.Team || !(_scripted ? OnSlashLine(origin, line, target) : _cut.Contains(target))) {

                continue;

            }

            // 一閃はどんな攻撃の途中でも必ず仰け反らせる（怯みの累積やスーパーアーマーに関わらない）。
            target.ReceiveDamage(new DamageInfo { Source = player, Damage = _settings.Damage, Knockback = Vector3.Zero, HitStop = 0.12f, ForceFlinch = true });
            _god.Effects.Spawn(_settings.ImpactEffect, target.AimPoint, Vector3.Zero, _settings.ImpactScale);

        }

        if (restoreInvulnerability) {

            _god.ScriptedInvulnerable = true;

        }

    }
    /// <summary>
    /// 敵の被弾形状が、画面に出た切れ目に重なるかを調べる。切れ目の各点から視線を伸ばし、形状に触れるかで判定する。距離は問わない。
    /// </summary>
    /// <param name="camera">描画に使うカメラ</param>
    /// <param name="locked">ロックオン中の相手。切れ目はこの相手を通る。していなければnull</param>
    /// <param name="enemy">調べる敵</param>
    /// <returns>重なればtrue</returns>
    private bool OnScreenCut(Camera camera, LockOnTarget? locked, Character enemy) {

        const float Step = 0.02f;
        // 画面の比は敵の位置に関わらず取れる。ロックオンの相手が画面に映っていなければ、画面効果と同じく中央を通す。
        if (!camera.TryScreenPoint((locked?.Character ?? enemy).AimPoint, out Vector2 anchor, out float aspect) || locked is null) {

            anchor = Vector2.Zero;

        }

        float angle = GameMath.DegreesToRadians(_settings.CutAngle);
        Vector2 along = new(MathF.Cos(angle), -MathF.Sin(angle));
        Vector2 across = new(-along.Y, along.X);
        Vector3 eye = camera.GameObject.Transform.GetPosition();
        float reach = Vector3.Distance(eye, enemy.AimPoint) * 2.0f + 10.0f;
        int wide = (int)MathF.Ceiling(_settings.CutHalfWidth / Step);
        int length = (int)MathF.Ceiling((aspect + 1.0f) / Step);
        for (int side = -wide; side <= wide; ++side) {

            Vector2 start = anchor + across * (wide > 0 ? _settings.CutHalfWidth * side / wide : 0.0f);
            for (int index = -length; index <= length; ++index) {

                Vector2 point = start + along * (index * Step);
                if (MathF.Abs(point.X) <= aspect * 0.5f && MathF.Abs(point.Y) <= 0.5f && Touches(eye, camera.ScreenDirection(point), reach, enemy)) {

                    return true;

                }

            }

        }

        return false;

    }
    /// <summary>
    /// 視線が敵の被弾形状に触れるかを、形状までの距離だけ進むことを繰り返して調べる。
    /// </summary>
    /// <param name="eye">視点</param>
    /// <param name="direction">単位の向き</param>
    /// <param name="reach">調べる長さ（m）</param>
    /// <param name="enemy">調べる敵</param>
    /// <returns>触れればtrue</returns>
    private static bool Touches(Vector3 eye, Vector3 direction, float reach, Character enemy) {

        float travelled = 0.0f;
        for (int step = 0; step < 48 && travelled < reach; ++step) {

            float distance = enemy.DistanceToHurtShape(eye + direction * travelled);
            if (distance < 0.05f) {

                return true;

            }

            travelled += distance;

        }

        return false;

    }
    /// <summary>
    /// 敵が一閃の線の上にいるかを調べる。演出の中の一閃で使う。線の向きの前方なら距離は問わず、線から横へhalfWidth（と体の半径）以内なら当たる。高さは問わない。
    /// </summary>
    /// <param name="origin">線の始まり（プレイヤーの狙い位置）</param>
    /// <param name="line">水平の線の向き</param>
    /// <param name="target">調べる敵</param>
    /// <returns>線の上にいればtrue</returns>
    private bool OnSlashLine(Vector3 origin, Vector3 line, Character target) {

        Vector3 offset = GameMath.Flat(target.AimPoint - origin);
        float along = Vector3.Dot(offset, line);
        float side = (offset - line * along).Length();
        return along >= -target.Settings.BodyRadius && side <= _settings.HalfWidth + target.Settings.BodyRadius;

    }
    /// <summary>
    /// 手の位置と、刃を伸ばす向きを求める。指の向きと前腕の向きを混ぜて揺れを抑える。
    /// </summary>
    /// <param name="hand">手の位置</param>
    /// <param name="direction">刃の向き</param>
    /// <returns>求められればtrue</returns>
    private bool TryGetHand(out Vector3 hand, out Vector3 direction) {

        direction = Vector3.UnitZ;
        PlayerController player = _god.Player;
        if (!EffekseerSpawner.TryGetBoneWorldPosition(player, _settings.HandBone, out hand)
            || !EffekseerSpawner.TryGetBoneWorldPosition(player, _settings.FingerBone, out Vector3 finger)
            || !EffekseerSpawner.TryGetBoneWorldPosition(player, _settings.ForearmBone, out Vector3 forearm)) {

            return false;

        }

        Vector3 along = finger - hand;
        Vector3 arm = hand - forearm;
        Vector3 mixed = (along.LengthSquared() > 1e-8f ? Vector3.Normalize(along) : Vector3.Zero)
            + (arm.LengthSquared() > 1e-8f ? Vector3.Normalize(arm) : Vector3.Zero);
        direction = mixed.LengthSquared() > 1e-8f ? Vector3.Normalize(mixed) : player.Forward;
        return true;

    }
    /// <summary>
    /// 向きをPitch・Yaw（度）にする。粒子のローカル+Zがその向きを向く。
    /// </summary>
    /// <param name="direction">単位の向き</param>
    /// <returns>Pitch・Yaw・Roll（度）</returns>
    private static Vector3 RotationOf(Vector3 direction) => new(GameMath.RadiansToDegrees(-MathF.Asin(Math.Clamp(direction.Y, -1.0f, 1.0f))),
        GameMath.RadiansToDegrees(MathF.Atan2(direction.X, direction.Z)), 0.0f);
    /// <summary>
    /// 満タンの妖精を出す位置（プレイヤーの足元からReadyHeightの高さ）を返す。
    /// </summary>
    /// <returns>位置</returns>
    private Vector3 ReadyPosition() => _god.Player.Position + Vector3.UnitY * _settings.ReadyHeight;
    /// <summary>
    /// 刃の粒子を消す。
    /// </summary>
    private void StopBlade() {

        foreach (NativeParticleEffect effect in _blade) {

            effect.Dispose();

        }

        _blade.Clear();

    }

}
