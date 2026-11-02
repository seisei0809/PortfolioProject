using System.Numerics;
using Seisei3DActionGame.Native;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 全画面の外周から背後の収束点へ吸収する、時間差のあるらせんの光だけを所有する。
/// </summary>
internal sealed class OrcFinisherAbsorption : IDisposable {

    /// <summary>
    /// 背後の収束点・現在の視点・表示生成の担当を保持する。
    /// </summary>
    private readonly OrcFinisherActors _actors;
    /// <summary>
    /// 開始属性の吸収Particle JSONを保持する。
    /// </summary>
    private readonly string _effect;
    /// <summary>
    /// 各筋の現在の周回と、解放する表示を保持する。
    /// </summary>
    private readonly List<Stream> _streams = [];

    /// <summary>
    /// 属性色の生成元と経路の担当を受け取る。
    /// </summary>
    /// <param name="actors">演出の俳優</param>
    /// <param name="effect">吸収用のParticle JSON</param>
    internal OrcFinisherAbsorption(OrcFinisherActors actors, string effect) {

        _actors = actors;
        _effect = effect;

    }

    /// <summary>
    /// 発射・中断・終了時に全ての吸収光を返す。
    /// </summary>
    public void Dispose() {

        foreach (Stream stream in _streams) {

            stream.Particle?.Dispose();

        }
        _streams.Clear();

    }

    /// <summary>
    /// 現在画面の上下左右から、右背後の収束点へ縮むらせんを実時間で進める。
    /// </summary>
    /// <param name="elapsed">収束開始からの連続した実秒数</param>
    /// <param name="center">描画後の右背後の収束点</param>
    internal void Update(float elapsed, Vector3 center) {

        OrcFinishAbsorptionSettings settings = _actors.Settings.Absorption;
        // Cameraが無い時は吸収の筋を進めず、描画済みの位置を残す。
        if (_actors.Boss.CameraRig is not { } cameraRig) {

            return;

        }

        CameraView view = cameraRig.CurrentView;
        Vector3 forward = Vector3.Normalize(view.LookAt - view.Position);
        GameMath.BasisFromForward(forward, out Vector3 right, out Vector3 up);
        float depth = MathF.Max(0.1f, Vector3.Dot(center - view.Position, forward));
        float halfHeight = depth * MathF.Tan(GameMath.DegreesToRadians(view.FieldOfView * 0.5f));
        float halfWidth = halfHeight * _actors.Boss.ViewAspect;
        Vector3 screenCenter = view.Position + forward * depth;
        for (int index = 0; index < settings.Count; ++index) {

            if (_streams.Count <= index) {

                _streams.Add(new Stream());

            }
            Stream stream = _streams[index];
            double clock = (double)elapsed / settings.TravelSeconds + (double)index / settings.Count;
            long cycle = (long)Math.Floor(clock);
            float progress = (float)(clock - cycle);
            // 矩形の外周を起点にし、中央以外の背後の収束点へも画面全方向から吸い込む。
            float angle = index * GameMath.GoldenAngle;
            float x = MathF.Cos(angle);
            float y = MathF.Sin(angle);
            float edge = settings.EdgeScale / MathF.Max(MathF.Abs(x), MathF.Abs(y));
            Vector3 start = screenCenter + right * (x * halfWidth * edge) + up * (y * halfHeight * edge);
            Vector3 delta = start - center;
            float turn = progress * settings.Turns * MathF.Tau;
            float u = Vector3.Dot(delta, right);
            float v = Vector3.Dot(delta, up);
            Vector3 spiral = right * (u * MathF.Cos(turn) - v * MathF.Sin(turn)) + up * (u * MathF.Sin(turn) + v * MathF.Cos(turn));
            Vector3 point = center + spiral * (1 - progress * progress);
            if (stream.Cycle != cycle) {

                // 背後の収束点から外周へ戻る瞬間のTrailをつながず、吸収した筋を返して再生成する。
                stream.Particle?.Dispose();
                stream.Particle = null;
                stream.Particle = _actors.Boss.CreateCinematicParticle(_effect, point);
                stream.Cycle = cycle;

            }
            NativeParticleEffect particle = stream.Particle ?? throw new InvalidOperationException("吸収の筋の粒子が生成されていない。");
            particle.SetPosition(point.X, point.Y, point.Z);
            particle.SetScale(MathF.Max(0.05f, MathF.Min(1, (1 - progress) * 10)));

        }

    }

    /// <summary>
    /// 一筋の現在の周期・位置と表示Handleを保持する。
    /// </summary>
    private sealed class Stream {

        /// <summary>
        /// 最後に生成した周期番号を取得または設定する。
        /// </summary>
        internal long Cycle { get; set; } = long.MinValue;
        /// <summary>
        /// この周期の吸収光を取得または設定する。
        /// </summary>
        internal NativeParticleEffect? Particle { get; set; }

    }

}
