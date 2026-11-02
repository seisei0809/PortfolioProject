using System.Numerics;
using Seisei3DActionGame.Native;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 妖精の群れの中心から、胸や顎などの命中位置へ同じ向きで直進する細い束を撃ち出す。
/// 群れは中心の周りに黄金角で並べ、発射は時間差をつけて、飛行は加速しながら直線で進める。
/// </summary>
internal sealed class FairyBoltStream : IDisposable {

    /// <summary>
    /// 光の表示を生成する担当のボスを保持する。
    /// </summary>
    private readonly OrcBossController _boss;
    /// <summary>
    /// 属性色のParticle JSONの表示Pathを保持する。
    /// </summary>
    private readonly string _effect;
    /// <summary>
    /// 発射前後の各光と所有Handleを保持する。
    /// </summary>
    private readonly List<Bolt> _bolts = [];
    /// <summary>
    /// 現在の束の形と速さを保持する。Launchで設定する。
    /// </summary>
    private FairyBoltShape _shape;

    /// <summary>
    /// 表示の生成先と属性色のParticle JSONを受け取る。
    /// </summary>
    /// <param name="boss">光の表示を生成するボス</param>
    /// <param name="effect">属性色のParticle JSONの表示Path</param>
    internal FairyBoltStream(OrcBossController boss, string effect) {

        _boss = boss;
        _effect = effect;

    }

    /// <summary>
    /// 命中・中断・終了で追加分のHandleをすべて返す。
    /// </summary>
    public void Dispose() {

        foreach (Bolt bolt in _bolts) {

            bolt.Particle?.Dispose();

        }
        _bolts.Clear();

    }

    /// <summary>
    /// 群れの中心と命中位置を固定し、平行な軌跡と短い時間差を作る。前の束は破棄する。
    /// </summary>
    /// <param name="launch">妖精の群れの中心</param>
    /// <param name="impact">命中位置</param>
    /// <param name="fallbackSide">進行方向が真上や真下の時に使う横方向</param>
    /// <param name="shape">束の形と速さ</param>
    internal void Launch(Vector3 launch, Vector3 impact, Vector3 fallbackSide, FairyBoltShape shape) {

        Dispose();
        _shape = shape;
        Vector3 direction = Vector3.Normalize(impact - launch);
        Vector3 right = Vector3.Cross(direction, Vector3.UnitY);
        right = right.LengthSquared() > 0.0001f ? Vector3.Normalize(right) : fallbackSide;
        Vector3 up = Vector3.Normalize(Vector3.Cross(right, direction));
        // 群れの内側の細い束に留め、すべて同じ方向へまっすぐ撃ち出す。
        float angleStep = GameMath.GoldenAngle;
        for (int index = 0; index < shape.Count; ++index) {

            float angle = index * angleStep;
            float radius = MathF.Sqrt((index + 0.5f) / shape.Count) * shape.Spread;
            Vector3 radial = (right * MathF.Cos(angle) + up * MathF.Sin(angle)) * radius;
            float delay = shape.LaunchWindow * index / Math.Max(1, shape.Count - 1);
            _bolts.Add(new Bolt(launch + radial, impact + radial, delay));

        }

    }
    /// <summary>
    /// 発射時刻を過ぎた光を生成し、加速しながら命中位置へ向けて動かす。
    /// </summary>
    /// <param name="elapsed">発射からの実時間</param>
    internal void Fly(float elapsed) {

        foreach (Bolt bolt in _bolts) {

            if (elapsed < bolt.Delay) {

                continue;

            }

            if (bolt.Particle is null) {

                bolt.Particle = _boss.CreateCinematicParticle(_effect, bolt.Start);
                bolt.Particle.SetScale(_shape.Scale);

            }
            float t = Math.Clamp((elapsed - bolt.Delay) / _shape.TravelSeconds, 0, 1);
            Vector3 point = Vector3.Lerp(bolt.Start, bolt.End, t * t);
            bolt.Particle.SetPosition(point.X, point.Y, point.Z);

        }

    }

    /// <summary>
    /// 一筋の固定した飛行経路と時間差を保持する。
    /// </summary>
    /// <param name="Start">始点</param>
    /// <param name="End">命中位置</param>
    /// <param name="Delay">発射までの時間差</param>
    private sealed record Bolt(Vector3 Start, Vector3 End, float Delay) {

        /// <summary>
        /// 発射後に生成した一筋の表示Handleを取得または設定する。
        /// </summary>
        internal NativeParticleEffect? Particle { get; set; }

    }

}
