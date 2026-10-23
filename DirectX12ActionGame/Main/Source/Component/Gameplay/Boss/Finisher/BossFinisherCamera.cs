using System.Numerics;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 被写体の周囲を回り込み、段階ごとの寄りと両者を収める構図を連続させる。
/// </summary>
internal sealed class BossFinisherCamera : ICameraDirector {

    /// <summary>
    /// 壁で視点を寄せたときに、視点から注視点までの奥行きの下限（m）。
    /// </summary>
    private const float MinimumRemainingDepth = 0.1f;
    /// <summary>
    /// 壁での画角拡張の上限（度）。
    /// </summary>
    private const float MaximumFieldOfView = 100.0f;
    /// <summary>
    /// 俳優と設定を保持する。
    /// </summary>
    private readonly BossFinisherActors _actors;
    /// <summary>
    /// 現在の構図を保持する。
    /// </summary>
    private BossFinishShotSettings _shot;
    /// <summary>
    /// 注視点の取得処理を保持する。
    /// </summary>
    private Func<Vector3> _target;
    /// <summary>
    /// 注視点と独立した撮影位置の基準を保持する。未指定なら注視点を使う。
    /// </summary>
    private Func<Vector3>? _anchor;
    /// <summary>
    /// 両者を収める距離を計算するかを保持する。
    /// </summary>
    private bool _pair;
    /// <summary>
    /// 次の描画で合流せず到着側の構図へ切り替えるかを保持する。
    /// </summary>
    private bool _cutPending;
    /// <summary>
    /// 現在のWorld位置・向き・画角を固定しているかを保持する。
    /// </summary>
    private bool _frozen;
    /// <summary>
    /// 現在の移動撮影を始めてからの実時間を保持する。
    /// </summary>
    private float _elapsed;
    /// <summary>
    /// 合流元の位置・注視点・画角を保持する。
    /// </summary>
    private CameraView _from;
    /// <summary>
    /// 前Frameの構図を保持する。
    /// </summary>
    private CameraView _view;
    /// <summary>
    /// 合流元の位置・注視点・画角の速度を保持する。
    /// </summary>
    private CameraView _fromVelocity;
    /// <summary>
    /// 現在の位置・注視点・画角の速度を保持する。
    /// </summary>
    private CameraView _velocity;
    /// <summary>
    /// 命中の揺れの残り時間を保持する。
    /// </summary>
    private float _shakeRemaining;
    /// <summary>
    /// 決めの突きの揺れの残り時間を保持する。
    /// </summary>
    private float _punchRemaining;
    /// <summary>
    /// 決めの突きの揺れの全体時間を保持する。
    /// </summary>
    private float _punchSeconds;
    /// <summary>
    /// 決めの突きの揺れの最大振幅（m）を保持する。
    /// </summary>
    private float _punchAmplitude;
    /// <summary>
    /// このFrameに加えた揺れの振幅（m）を保持する。
    /// </summary>
    private float _shakeAmplitude;

    /// <summary>
    /// このFrameに加えた揺れの振幅（m）を取得する。揺れのない時は0。
    /// </summary>
    public float ShakeAmplitude => _shakeAmplitude;
    /// <summary>
    /// 妖精の塊の命中時だけ強い振動を返し、ヒットストップと同じ時間で減衰させる。着地や構図の揺れは振動へ変えない。
    /// </summary>
    public float? RumbleStrength => _frozen ? 0.0f : Math.Clamp(_shakeRemaining / _actors.Settings.Timing.HitStop, 0.0f, 1.0f);

    /// <summary>
    /// 前の構図からの合流と、構図内の移動を両方終えたかを取得する。
    /// </summary>
    internal bool IsMoveComplete => !_cutPending && _elapsed >= MathF.Max(_shot.BlendSeconds, _shot.TravelSeconds);
    /// <summary>
    /// 最初の構図を設定する。
    /// </summary>
    /// <param name="actors">演出の俳優</param>
    internal BossFinisherCamera(BossFinisherActors actors) {

        _actors = actors;
        _shot = actors.Settings.Shots["leap"];
        _target = () => actors.Boss.AimPoint;
        _view = actors.Boss.CameraRig?.CurrentView ?? Desired();
        _from = _view;

    }

    /// <summary>
    /// 設定の相対位置と画角から視点を求める。
    /// </summary>
    /// <param name="deltaSeconds">実時間</param>
    /// <returns>このFrameの視点</returns>
    public CameraView Evaluate(float deltaSeconds) {

        if (_frozen) {

            _shakeAmplitude = 0.0f;
            return ConstrainView(_view);

        }

        _elapsed += deltaSeconds;
        CameraView desired = Desired();
        if (_cutPending) {

            _cutPending = false;
            _from = _view = desired;
            _fromVelocity = _velocity = default;

        }
        float t = Math.Clamp(_elapsed / _shot.BlendSeconds, 0, 1);
        (Func<float, float> blendCurve, bool carriesVelocity) = s_easeCurves[_shot.Ease];
        float blend = blendCurve(t);
        float carry = carriesVelocity ? _elapsed * (1 - t) * (1 - t) : 0;
        // 合流中だけ直前の速度を引き継ぎ、遅延追従を残さず指定時間に着く。
        CameraView next = new(
            Vector3.Lerp(_from.Position, desired.Position, blend) + _fromVelocity.Position * carry,
            Vector3.Lerp(_from.LookAt, desired.LookAt, blend) + _fromVelocity.LookAt * carry,
            float.Lerp(_from.FieldOfView, desired.FieldOfView, blend) + _fromVelocity.FieldOfView * carry);
        if (_shot.OrbitBlend && t < 1) {

            // 被写体の前後を結ぶ直線で人物を横切らず、現在の構図から水平な円弧で回る。
            next = next with { Position = BlendAroundTarget(_from, desired, blend) };

        }
        next = ConstrainView(next);
        if (deltaSeconds > 0) {

            _velocity = new((next.Position - _view.Position) / deltaSeconds, (next.LookAt - _view.LookAt) / deltaSeconds, (next.FieldOfView - _view.FieldOfView) / deltaSeconds);

        }
        _view = next;
        _shakeRemaining = Math.Max(0, _shakeRemaining - deltaSeconds);
        _punchRemaining = Math.Max(0, _punchRemaining - deltaSeconds);
        float shake = _shakeRemaining / _actors.Settings.Timing.HitStop * _actors.Settings.Motion.Shake;
        Vector3 jitter = _actors.Side * (MathF.Sin(_shakeRemaining * MathF.Tau / _actors.Settings.Timing.HitStop) * shake);
        // 決めの突きは残り時間に比例して振幅を減らし、視点の位置だけへ加える。
        if (_punchRemaining > 0) {

            jitter += _actors.Side * (MathF.Sin(_punchRemaining * MathF.Tau / _punchSeconds) * (_punchRemaining / _punchSeconds) * _punchAmplitude);

        }
        // 人物を狙う注視点は保ち、視点だけを揺らして背景へカメラの振動を出す。
        float envelope = Math.Clamp(_elapsed / _actors.Settings.Timing.Intro, 0, 1);
        // 揺れの振幅は、背景の振動・決めの突きの合計で表示へ渡す。
        float punchAmplitude = _punchRemaining > 0 ? MathF.Abs(_punchAmplitude) * _punchRemaining / _punchSeconds : 0.0f;
        _shakeAmplitude = _shot.ShakeAmplitude * envelope + MathF.Abs(shake) + punchAmplitude;
        CameraView charged = BossCameraShake.Apply(next, _elapsed, _shot.ShakeAmplitude * envelope, _shot.ShakeFrequency);
        return charged with { Position = _actors.ConstrainCamera(charged.Position + jitter) };

    }

    /// <summary>
    /// 構図と注視点の責務を切り替える。
    /// </summary>
    /// <param name="name">検証済みの構図名</param>
    /// <param name="target">注視点</param>
    /// <param name="pair">両者を画角へ収めるか</param>
    /// <param name="anchor">注視点とは別の撮影位置の基準</param>
    internal void MoveTo(string name, Func<Vector3> target, bool pair = false, Func<Vector3>? anchor = null) {

        _shot = _actors.Settings.Shots[name];
        _target = target;
        _anchor = anchor;
        _pair = pair;
        _from = _view;
        _fromVelocity = _velocity;
        _elapsed = 0;
        _cutPending = false;
        _frozen = false;

    }
    /// <summary>
    /// 現在の構図をその場に固定し、被写体の位置と直前の速度を追わない。
    /// </summary>
    internal void Freeze() {

        _frozen = true;
        _cutPending = false;
        _velocity = _fromVelocity = default;

    }
    /// <summary>
    /// 新しい構図へ即座に切り替え、移動前の速度を持ち越さない。
    /// </summary>
    /// <param name="name">検証済みの構図名</param>
    /// <param name="target">切替後の注視点</param>
    /// <param name="anchor">注視点と独立した撮影位置の基準</param>
    internal void CutTo(string name, Func<Vector3> target, Func<Vector3>? anchor = null) {

        MoveTo(name, target, anchor: anchor);
        _cutPending = true;

    }
    /// <summary>
    /// 命中時の短い揺れを開始する。
    /// </summary>
    internal void Impact() => _shakeRemaining = _actors.Settings.Timing.HitStop;
    /// <summary>
    /// 決めの瞬間の短い突きの揺れを開始する。揺れは視点の位置だけへ加え、注視点は動かさない。
    /// </summary>
    /// <param name="seconds">揺れの実秒数</param>
    /// <param name="amplitude">揺れの最大振幅（m）</param>
    internal void Punch(float seconds, float amplitude) {

        _punchSeconds = seconds;
        _punchAmplitude = amplitude;
        _punchRemaining = seconds;

    }
    /// <summary>
    /// 顔の注視点を描画後の頭の骨から求める。
    /// </summary>
    /// <returns>Playerの顔のWorld位置</returns>
    internal Vector3 Face() => (EffekseerSpawner.TryGetBoneWorldPosition(_actors.Player, _actors.Boss.Profile.Qte.PlayerFaceBone, out Vector3 head) ? head : _actors.Player.AimPoint) + Vector3.UnitY * _actors.Boss.Profile.Qte.PlayerFaceOffsetY;

    /// <summary>
    /// 点が直前に返した構図の視野の外かを、画角に余白を足した範囲で判定する。カメラの後ろも外とみなす。
    /// </summary>
    /// <param name="point">調べるWorld位置</param>
    /// <param name="marginDegrees">画角の外側へ足す余白（度）</param>
    /// <returns>視野の外ならtrue</returns>
    internal bool IsOutOfView(Vector3 point, float marginDegrees) {

        Vector3 forward = Vector3.Normalize(_view.LookAt - _view.Position);
        GameMath.BasisFromForward(forward, out Vector3 right, out Vector3 up);
        Vector3 delta = point - _view.Position;
        float depth = Vector3.Dot(delta, forward);
        if (depth <= 0.0f) {

            return true;

        }

        float vertical = _view.FieldOfView * MathF.PI / 360 + GameMath.DegreesToRadians(marginDegrees);
        float horizontal = GameMath.HorizontalHalfAngle(vertical, _actors.Boss.ViewAspect);
        return MathF.Abs(Vector3.Dot(delta, right)) > depth * MathF.Tan(horizontal) || MathF.Abs(Vector3.Dot(delta, up)) > depth * MathF.Tan(vertical);

    }
    /// <summary>
    /// 合流の進め方ごとに、時間割合から合流率への曲線と直前の速度を引き継ぐかを保持する。
    /// </summary>
    private static readonly Dictionary<string, (Func<float, float> Blend, bool CarriesVelocity)> s_easeCurves = new() {

        ["smooth"] = (t => GameMath.SmoothStep(t), true),
        ["out"] = (t => 1 - (1 - t) * (1 - t) * (1 - t), false)

    };
    /// <summary>
    /// 注視点の移動へ追従しながら、現在位置から被写体の周囲を最短角の円弧で回り込む。
    /// </summary>
    /// <param name="from">合流元の構図</param>
    /// <param name="to">合流先の構図</param>
    /// <param name="blend">緩急を付けた合流率</param>
    /// <returns>被写体までの水平距離を保つ視点</returns>
    private static Vector3 BlendAroundTarget(CameraView from, CameraView to, float blend) {

        Vector3 start = from.Position - from.LookAt;
        Vector3 end = to.Position - to.LookAt;
        float startAngle = MathF.Atan2(start.X, start.Z);
        float endAngle = MathF.Atan2(end.X, end.Z);
        float turn = MathF.Atan2(MathF.Sin(endAngle - startAngle), MathF.Cos(endAngle - startAngle));
        float angle = startAngle + turn * blend;
        float radius = float.Lerp(new Vector2(start.X, start.Z).Length(), new Vector2(end.X, end.Z).Length(), blend);
        Vector3 look = Vector3.Lerp(from.LookAt, to.LookAt, blend);
        return look + new Vector3(MathF.Sin(angle) * radius, float.Lerp(start.Y, end.Y, blend), MathF.Cos(angle) * radius);

    }
    /// <summary>
    /// 移動撮影の相対位置を評価し、必要な構図だけ両者と斧を収める。
    /// </summary>
    /// <returns>合流先の構図</returns>
    private CameraView Desired() {

        float t = TravelProgress();
        float fov = float.Lerp(_shot.Start.FieldOfView, _shot.End.FieldOfView, t);
        Vector3 look = _target();
        Vector3 offset = OrbitOffset(t);
        if (_pair) {

            Vector3[] points = PairPoints();
            look = (points.Aggregate(Vector3.Min) + points.Aggregate(Vector3.Max)) * 0.5f;
            offset = PairOffset(points, look, offset, fov);

        }

        // 注視点だけを上下へずらし、撮影位置は同じ相対構図で追従させる。
        look += Vector3.UnitY * _shot.LookHeight;
        Vector3 position = (_anchor?.Invoke() ?? look) + offset;
        return Frame(position, look, fov);

    }
    /// <summary>
    /// 移動撮影の進行率を求める。回り込みの構図だけ終端で速度を落とす。
    /// </summary>
    /// <returns>0から1の進行率</returns>
    private float TravelProgress() {

        float t = Math.Clamp(_elapsed / _shot.TravelSeconds, 0, 1);
        if (_shot.OrbitBlend) {

            // 回り込みの終端で移動の速度も落とし、腕を広げ始める前に構図を落ち着かせる。
            t = GameMath.SmoothStep(t);

        }

        return t;

    }
    /// <summary>
    /// 始点と終点の距離・角度・高さを合わせ、被写体の周囲を回る相対位置を求める。
    /// </summary>
    /// <param name="t">移動の進行率</param>
    /// <returns>注視点からの相対位置</returns>
    private Vector3 OrbitOffset(float t) {

        BossClashShotSettings start = _shot.Start;
        BossClashShotSettings end = _shot.End;
        // 位置を直線で結んで被写体を横切らず、水平距離を保った円弧で回り込む。
        float startRadius = new Vector2(start.Distance, start.Side).Length();
        float endRadius = new Vector2(end.Distance, end.Side).Length();
        float angle = float.Lerp(MathF.Atan2(start.Side, start.Distance), MathF.Atan2(end.Side, end.Distance), t);
        angle += GameMath.DegreesToRadians(_shot.YawDegrees);
        float radius = float.Lerp(startRadius, endRadius, t);
        Vector3 axis = _actors.Axis;
        Vector3 side = _actors.Side;
        if (_shot.PlayerFront) {

            // Playerの水平な正面を距離の軸にし、顔の前から撮る。
            Vector3 front = new(_actors.Player.Forward.X, 0, _actors.Player.Forward.Z);
            axis = front.LengthSquared() > float.Epsilon ? Vector3.Normalize(front) : _actors.Axis;
            side = GameMath.RightOf(axis);

        }

        return (axis * MathF.Cos(angle) + side * MathF.Sin(angle)) * radius + Vector3.UnitY * float.Lerp(start.Height, end.Height, t);

    }
    /// <summary>
    /// 両者と斧の骨の位置を集める。骨が無い時は注視点を代わりに使う。
    /// </summary>
    /// <returns>Player・顔・ボス・頭・斧の位置</returns>
    private Vector3[] PairPoints() {

        // 足元・頭・武器を同じ視野へ入れ、包囲球で余白を取りすぎないよう投影幅で距離を求める。
        Vector3 bossHead = EffekseerSpawner.TryGetBoneWorldPosition(_actors.Boss, _actors.Boss.Profile.Model.FaceBone, out Vector3 head) ? head : _actors.Boss.AimPoint;
        Vector3 axe = EffekseerSpawner.TryGetBoneWorldPosition(_actors.Boss, _actors.Boss.Profile.Model.AxeBone, out Vector3 weapon) ? weapon : _actors.Boss.AimPoint;
        return [_actors.Player.Position, Face(), _actors.Boss.Position, bossHead, axe];

    }
    /// <summary>
    /// 集めた点が画角へ収まる距離を求め、その距離の相対位置を返す。
    /// </summary>
    /// <param name="points">収める点</param>
    /// <param name="look">収める中心</param>
    /// <param name="offset">距離を求める前の相対位置</param>
    /// <param name="fov">縦の画角（度）</param>
    /// <returns>中心からの相対位置</returns>
    private Vector3 PairOffset(Vector3[] points, Vector3 look, Vector3 offset, float fov) {

        float vertical = fov * MathF.PI / 360;
        float horizontal = GameMath.HorizontalHalfAngle(vertical, _actors.Boss.ViewAspect);
        Vector3 eye = Vector3.Normalize(offset);
        GameMath.BasisFromForward(eye, out Vector3 right, out Vector3 up);
        float distance = offset.Length();
        float padding = MathF.Max(_actors.Boss.Settings.BodyRadius, _actors.Player.Settings.BodyRadius);
        foreach (Vector3 point in points) {

            Vector3 delta = point - look;
            float width = (MathF.Abs(Vector3.Dot(delta, right)) + padding) / MathF.Tan(horizontal);
            float height = (MathF.Abs(Vector3.Dot(delta, up)) + padding) / MathF.Tan(vertical);
            distance = MathF.Max(distance, Vector3.Dot(delta, eye) + MathF.Max(width, height) * _actors.Settings.Motion.PairMargin);

        }

        return eye * distance;

    }
    /// <summary>
    /// 撮影位置と注視点から画角内の位置を決め、壁の内側へ収めた構図を作る。
    /// </summary>
    /// <param name="position">撮影位置</param>
    /// <param name="look">注視点</param>
    /// <param name="fov">縦の画角（度）</param>
    /// <returns>壁内の構図</returns>
    private CameraView Frame(Vector3 position, Vector3 look, float fov) {

        Vector3 forward = Vector3.Normalize(look - position);
        GameMath.BasisFromForward(forward, out Vector3 rightAxis, out Vector3 upAxis);
        float depth = Vector3.Distance(position, look);
        float halfHeight = depth * MathF.Tan(fov * MathF.PI / 360);
        Vector3 framing = rightAxis * ((0.5f - _shot.FrameX) * 2 * halfHeight * _actors.Boss.ViewAspect)
            + upAxis * ((_shot.FrameY - 0.5f) * 2 * halfHeight);
        Vector3 framedLook = _actors.ConstrainCamera(look + framing);
        Vector3 framedEye = position + framing;
        Vector3 constrainedEye = _actors.ConstrainCamera(framedEye);
        // 壁で視点が近づいた場合は画角を広げ、両者の構図が極端に切れないようにする。
        if (Vector3.DistanceSquared(framedEye, constrainedEye) > 0.000001f) {

            float remainingDepth = MathF.Max(MinimumRemainingDepth, Vector3.Dot(framedLook - constrainedEye, forward));
            fov = WidenFieldOfView(fov, halfHeight, remainingDepth);

        }

        return ConstrainView(new CameraView(constrainedEye, framedLook, fov));

    }
    /// <summary>
    /// 壁で近づいた視点から同じ広さを写すために必要な画角を求め、上限で止める。
    /// </summary>
    /// <param name="fov">現在の縦の画角（度）</param>
    /// <param name="halfHeight">注視点での画面の半分の高さ</param>
    /// <param name="remainingDepth">壁内の視点から注視点までの奥行き</param>
    /// <returns>広げた後の縦の画角（度）</returns>
    private static float WidenFieldOfView(float fov, float halfHeight, float remainingDepth) => MathF.Min(MaximumFieldOfView, MathF.Max(fov, 2 * MathF.Atan(halfHeight / remainingDepth) * 180 / MathF.PI));
    /// <summary>
    /// 視点と注視点を内側へ収め、壁外の注視点からの遮蔽補正による逆戻りも防ぐ。
    /// </summary>
    /// <param name="view">合流または構図計算後の視点</param>
    /// <returns>壁内の有限な視線を持つ構図</returns>
    private CameraView ConstrainView(CameraView view) {

        Vector3 eye = _actors.ConstrainCamera(view.Position);
        Vector3 look = _actors.ConstrainCamera(view.LookAt);
        Vector2 horizontal = new(look.X - eye.X, look.Z - eye.Z);
        if (horizontal.LengthSquared() <= 0.000001f) {

            look = new Vector3(_actors.Boss.Position.X, look.Y, _actors.Boss.Position.Z);

        }
        return new CameraView(eye, look, view.FieldOfView);

    }

}
