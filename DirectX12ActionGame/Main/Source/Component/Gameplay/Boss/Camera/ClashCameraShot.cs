using System.Numerics;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// せめぎあいのカメラ。構図（接点の寄り、ボスの顔、Playerの顔、全景、基準の横位置）を時間で一定間隔に切り替える。
/// 入力では構図も寄りも揺れも変えず、背景の戦いを独立して見せる。接点の構図は基準を保って細かく振動し、人物の構図も常時の細かな揺れを加える。闘技場の壁の外や向こうへは回り込まない。
/// 構図の選択は ClashShotSelector、壁際の制限は ClashArenaLimit が担当する。
/// </summary>
internal sealed class ClashCameraShot : ICameraDirector {

    /// <summary>
    /// 近い構図の振動を、注視点までの距離の何割までに抑えるかの割合。
    /// </summary>
    private const float NearShakeDistanceRatio = 0.03f;
    /// <summary>
    /// カメラの設定を保持する。
    /// </summary>
    private readonly BossClashCameraSettings _settings;
    /// <summary>
    /// 押し合いの状態を保持する。
    /// </summary>
    private readonly ClashModel _model;
    /// <summary>
    /// 現在の接点のWorld位置を返す関数を保持する。
    /// </summary>
    private readonly Func<Vector3> _contact;
    /// <summary>
    /// ボスの顔のWorld位置を返す関数を保持する。
    /// </summary>
    private readonly Func<Vector3> _bossHead;
    /// <summary>
    /// Playerの顔のWorld位置を返す関数を保持する。
    /// </summary>
    private readonly Func<Vector3> _playerHead;
    /// <summary>
    /// ボスからPlayerへ向かう水平な単位ベクトルを保持する。
    /// </summary>
    private readonly Vector3 _axis;
    /// <summary>
    /// Cameraが居てよい闘技場の円を保持する。
    /// </summary>
    private readonly ClashArenaLimit _arena;
    /// <summary>
    /// 構図の順番を選ぶ部品を保持する。
    /// </summary>
    private readonly ClashShotSelector _selector;
    /// <summary>
    /// 経過秒数を保持する。回り込みの位相に使う。
    /// </summary>
    private float _time;
    /// <summary>
    /// 構図の番号（時間で進む分と正しい入力の連続で進めた分の合計）を保持する。変わると構図を切り替える。
    /// </summary>
    private int _cutSerial = -1;
    /// <summary>
    /// 現在の構図の名前を保持する。
    /// </summary>
    private string _shot;
    /// <summary>
    /// 現在の構図で、横ずれの向きを反転して壁から離れる側を使うかを保持する。構図を切り替えた時に決める。
    /// </summary>
    private bool _mirrored;
    /// <summary>
    /// 平滑化したカメラ位置を保持する。
    /// </summary>
    private Vector3 _position;
    /// <summary>
    /// 平滑化した画角を保持する。
    /// </summary>
    private float _fieldOfView;
    /// <summary>
    /// 位置を初期化済みかを保持する。
    /// </summary>
    private bool _initialized;
    /// <summary>
    /// 接点の構図へ切り替えた瞬間の定点視点を保持する。
    /// </summary>
    private CameraView _heldView;
    /// <summary>
    /// このFrameに加えた揺れの振幅（m）を保持する。
    /// </summary>
    private float _shakeAmplitude;
    /// <summary>
    /// 斧と妖精のせめぎあいが始まり、結果がまだ出ていないかを保持する。
    /// </summary>
    private bool _struggling;

    /// <summary>
    /// このFrameに加えた揺れの振幅（m）を取得する。揺れのない時は0。
    /// </summary>
    public float ShakeAmplitude => _shakeAmplitude;
    /// <summary>
    /// せめぎあいの開始から結果まで、構図の距離や入力の有無に依存しない一定の振動を返す。
    /// </summary>
    public float? RumbleStrength => _struggling ? 0.5f : 0.0f;
    /// <summary>
    /// せめぎあいの終了で振動を確実に止め、結果のTimelineの揺れから再開させない。
    /// </summary>
    public bool RumbleFromTimeline => false;

    /// <summary>
    /// 押し合いと接点を読むカメラを設定する。
    /// </summary>
    /// <param name="settings">カメラの設定</param>
    /// <param name="model">押し合いの状態</param>
    /// <param name="contact">現在の接点のWorld位置を返す関数</param>
    /// <param name="bossHead">ボスの顔のWorld位置を返す関数</param>
    /// <param name="playerHead">Playerの顔のWorld位置を返す関数</param>
    /// <param name="boss">ボスの足元</param>
    /// <param name="player">Playerの足元</param>
    /// <param name="arenaRadius">Playerが動ける闘技場の半径（m）</param>
    internal ClashCameraShot(BossClashCameraSettings settings, ClashModel model, Func<Vector3> contact, Func<Vector3> bossHead, Func<Vector3> playerHead, Vector3 boss, Vector3 player, float arenaRadius) {

        _settings = settings;
        _model = model;
        _contact = contact;
        _bossHead = bossHead;
        _playerHead = playerHead;
        _axis = GameMath.FlatDirection(player - boss, 1.0e-4f, Vector3.UnitZ);
        _arena = new ClashArenaLimit(arenaRadius + settings.WallMargin);
        _selector = new ClashShotSelector(settings);
        _fieldOfView = settings.FieldOfView;
        _shot = settings.Sequence[0];

    }

    /// <summary>
    /// 押し合いの状況から構図を選び、視点を決める。
    /// </summary>
    /// <param name="deltaSeconds">このFrameで進める実時間の秒数</param>
    /// <returns>Cameraの視点</returns>
    public CameraView Evaluate(float deltaSeconds) {

        _time += deltaSeconds;
        (string wanted, int serial) = _selector.Choose(_time, _model);
        bool cut = serial != _cutSerial || wanted != _shot;
        _shot = wanted;
        _cutSerial = serial;
        Vector3 contact = _contact();
        Vector3 side = GameMath.LeftOf(_axis);
        BossClashShotSettings shotSettings = _settings.Shots.GetValueOrDefault(_shot) ?? new BossClashShotSettings() { FieldOfView = _settings.FieldOfView };
        ClashShot shot = ClashShotRegistry.Get(_shot);
        if (shot.HoldView && !cut && _initialized) {

            return ShakeView(_heldView);

        }

        ClashShotContext context = new(contact, _bossHead(), _playerHead(), _axis, side, _time);
        if (cut || !_initialized) {

            // 通常は同じ撮影側を保つ。希望位置が壁外へ出る場合だけ、内側へ寄れる反対側を選ぶ。
            Vector3 preferred = shot.Compute(context, shotSettings, _settings).Position;
            Vector3 alternate = shot.Compute(context with { Side = -side }, shotSettings, _settings).Position;
            _mirrored = _arena.IsOutside(preferred) && ClashArenaLimit.HorizontalRadius(alternate) < ClashArenaLimit.HorizontalRadius(preferred);

        }

        if (_mirrored) {

            context = context with { Side = -side };

        }

        (Vector3 desired, Vector3 look) = shot.Compute(context, shotSettings, _settings);
        desired = _arena.KeepInside(desired, look);
        float blend = GameMath.ExpBlend(_settings.Sharpness, deltaSeconds);
        float baseFov = shot.BaseFieldOfView(_settings, shotSettings);
        if (shot.HoldView) {

            // 人物や接点が動いても、この構図の間は振動前の位置・注視点・画角を保つ。
            _position = desired;
            _fieldOfView = baseFov;
            _initialized = true;
            _heldView = new CameraView(desired, look, baseFov);
            return ShakeView(_heldView);

        }

        if (cut || !_initialized) {

            // 構図が変わった瞬間は滑らせず、切り替える。
            _position = desired;
            _fieldOfView = baseFov;
            _initialized = true;

        }
        else {

            _position = Vector3.Lerp(_position, desired, blend);
            _fieldOfView += (baseFov - _fieldOfView) * blend;

        }

        return ShakeView(new CameraView(_position, look, _fieldOfView));

    }

    /// <summary>
    /// 斧が接触した姿勢で基準を撮り直し、せめぎあいの振動を始める。
    /// </summary>
    internal void Reframe() {

        _initialized = false;
        _struggling = true;

    }
    /// <summary>
    /// 結果が出たので、結果用の構図へ切り替える。
    /// </summary>
    internal void ShowResult() {

        _struggling = false;
        _selector.ShowResult();

    }

    /// <summary>
    /// 基準へ実時間の細かな振動を常に加える。近景では距離に合わせて振幅を抑える。
    /// </summary>
    /// <param name="view">振動を蓄積しない基準の構図</param>
    /// <returns>注視点を保って視点だけを振動させた構図</returns>
    private CameraView ShakeView(CameraView view) {

        float amplitude = _settings.Shake;
        float distance = Vector3.Distance(view.Position, view.LookAt);
        amplitude = Math.Min(amplitude, distance * NearShakeDistanceRatio);
        _shakeAmplitude = amplitude;
        CameraView shaken = BossCameraShake.Apply(view, _time, amplitude, _settings.ShakeFrequency);
        return shaken with { Position = _arena.KeepInside(shaken.Position, shaken.LookAt) };

    }

}
