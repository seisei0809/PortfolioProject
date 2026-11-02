using System.Numerics;
using Seisei3DActionGame.Native;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 横薙ぎの1体分の軌跡。発射時に払いの中心と面を固定し、弧の上の位置・爪の残像・箱による接触を担当する。
/// </summary>
internal sealed class SweepFairyFlight : IFairyFlight {

    /// <summary>
    /// 発射1回の共有値（対象・命中処理・残像の設定）を保持する。
    /// </summary>
    private readonly FairyVolley _volley;
    /// <summary>
    /// 払いの形（角度・時刻・判定の大きさ）を保持する。
    /// </summary>
    private readonly FairySweepSettings _sweep;
    /// <summary>
    /// 満タン時の倍率を掛けた払いの左右の半径を保持する。
    /// </summary>
    private readonly float _radius;
    /// <summary>
    /// この妖精が担当する爪の高さのずれ（m）を保持する。
    /// </summary>
    private readonly float _lane;
    /// <summary>
    /// 弧の始点から払い終了まで、最初の相手へ一度だけ接触を通知する箱を保持する。
    /// </summary>
    private readonly HeavyBoxContact _contact;
    /// <summary>
    /// 発射時に固定した払いの中心を保持する。
    /// </summary>
    private Vector3 _center;
    /// <summary>
    /// 発射時に固定した払いの前方向を保持する。
    /// </summary>
    private Vector3 _forward;
    /// <summary>
    /// 弧に沿って動く爪の残像のEffectを保持する。作るまではnull。
    /// </summary>
    private NativeParticleEffect? _trail;

    /// <summary>
    /// 対象へ到達するまでの秒数を取得する。
    /// </summary>
    public float ArriveSeconds => _volley.TimelineEvent.Arrive;

    /// <summary>
    /// 弧の始点へ着くまでの秒数を取得する。
    /// </summary>
    internal float EntrySeconds => _sweep.EntrySeconds;
    /// <summary>
    /// 弧を描く秒数を取得する。
    /// </summary>
    internal float Seconds => _sweep.Seconds;
    /// <summary>
    /// 発射1回の共有値、払いの形、この妖精の並び位置を受け取り、判定の箱を作る。
    /// </summary>
    /// <param name = "volley">発射1回の共有値</param>
    /// <param name = "sweep">払いの形の設定</param>
    /// <param name = "index">発射の中での妖精の並び番号</param>
    /// <param name = "count">発射する妖精の数</param>
    internal SweepFairyFlight(FairyVolley volley, FairySweepSettings sweep, int index, int count) {

        _volley = volley;
        _sweep = sweep;
        float scale = volley.SweepScale;
        _radius = sweep.Radius * scale;
        // 爪の間隔は満タンの倍率で広げ、隣の爪と高さをずらす。
        _lane = (index - (count - 1) * 0.5f) * (sweep.Spacing * scale);
        bool isLast = index == count - 1;
        // 箱は満タンの倍率で幅だけ広げ、到達した最初の相手へ命中を渡す。
        Vector3 size = new(sweep.HitboxSize[0] * scale, sweep.HitboxSize[1], sweep.HitboxSize[2]);
        _contact = new HeavyBoxContact(volley.Owner, volley.HitCenter, size, volley.HitYaw,
            touched => volley.Arrive(touched, touched.AimPoint, isLast));

    }

    /// <summary>
    /// 発射指示を受けた時点の対象と所有者の向きから、払いの中心と前方向を固定する。遅延や対象の移動で払いの面を曲げない。
    /// </summary>
    /// <param name = "body">妖精の位置と所有者の状態を扱う窓口</param>
    public void Prepare(IFairyFlightBody body) {

        _center = _volley.TargetPoint();
        _forward = GameMath.FlatDirection(_center - body.OwnerAimPoint, 1.0e-6f, body.OwnerForward);

    }
    /// <summary>
    /// 手元から払いを始める区間を作る。払いの面は固定済みの値を使う。
    /// </summary>
    /// <param name = "body">妖精の位置と所有者の状態を扱う窓口</param>
    /// <returns>横薙ぎの区間</returns>
    public IFairyFlightPhase Launch(IFairyFlightBody body) {

        return new SweepFairyFlightPhase(this, body.Position);

    }
    /// <summary>
    /// 払いの終わりや取消で、箱を返して判定を解放する。
    /// </summary>
    public void Release() {

        _contact.Dispose();

    }

    /// <summary>
    /// 払いの弧の上で、指定の進行率の爪の位置を求める。符号だけで左右を反転する。
    /// </summary>
    /// <param name = "progress">弧の進行率（0から1）</param>
    /// <param name = "body">妖精の位置と所有者の状態を扱う窓口</param>
    /// <returns>Playerの体より前へ収めた爪のWorld位置</returns>
    internal Vector3 PointAt(float progress, IFairyFlightBody body) {

        float angle = GameMath.DegreesToRadians((progress - 0.5f) * _sweep.Degrees);
        Vector3 right = GameMath.RightOf(_forward);
        Vector3 point = _center + right * (MathF.Sin(angle) * _radius) + Vector3.UnitY * _lane;
        float distanceFromOwner = Vector3.Dot(point - body.OwnerAimPoint, _forward);
        // 爪が体の内側に入らないよう、体の半径の外へ押し出す。
        return point + _forward * MathF.Max(0.0f, body.OwnerBodyRadius - distanceFromOwner);

    }
    /// <summary>
    /// 爪の位置を残像へ送り、箱で接触を判定する。残像は最初の一回だけ作る。
    /// </summary>
    /// <param name = "position">今回の爪のWorld位置</param>
    internal void Move(Vector3 position) {

        string trailPath = _volley.TrailPath;
        if (!string.IsNullOrWhiteSpace(trailPath)) {

            _trail ??= _volley.Effects?.Spawn(effect: trailPath, position: position, scale: _volley.EffectScale, owner: _volley.Owner);

        }

        if (_trail is not null) {

            _volley.Effects?.Move(_trail, position);

        }

        _contact.Tick();

    }
    /// <summary>
    /// 弧の終点へ到達した時に、箱を有効化して接触を受け付ける。
    /// </summary>
    internal void OnArrive() {

        _contact.Begin();

    }

}
