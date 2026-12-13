using System.Numerics;
using Seisei3DActionGame.Assets;
using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 判定の位置と形から地形への投影と立体の波を更新し、表示をまとめて解除する。
/// </summary>
internal abstract class BossAreaVisual : IDisposable {

    /// <summary>
    /// この表示が所有する再生Handleを保持する。
    /// </summary>
    private readonly List<EffekseerInstance> _instances = [];
    /// <summary>
    /// 地形へ投影する床表示の寿命を保持する。
    /// </summary>
    private readonly List<Decal> _decals = [];

    /// <summary>
    /// 表示を所有するボスを取得する。
    /// </summary>
    protected BossController Owner { get; }
    /// <summary>
    /// 判定の唯一の形・範囲を取得する。
    /// </summary>
    protected StrikeTimelineEvent Definition { get; }
    /// <summary>
    /// ボスの表示係数を取得する。
    /// </summary>
    protected BossAreaSettings Settings => Owner.Profile.Areas;

    /// <summary>
    /// 所有者と判定を受け取る。
    /// </summary>
    /// <param name="owner">所有者</param>
    /// <param name="definition">判定の設定</param>
    protected BossAreaVisual(BossController owner, StrikeTimelineEvent definition) {

        Owner = owner;
        Definition = definition;

    }
    /// <summary>
    /// 再生をすべて停止してHandleを解放する。
    /// </summary>
    public void Dispose() {

        foreach (EffekseerInstance instance in _instances) {

            instance.Stop();
            instance.Dispose();

        }

        _instances.Clear();
        foreach (Decal decal in _decals) {

            decal.Dispose();

        }
        _decals.Clear();

    }

    /// <summary>
    /// 位置・向き・溜まり具合を同じ判定の情報から更新する。
    /// </summary>
    /// <param name="volume">判定と共有する位置・向き・輪の進行度</param>
    /// <param name="fill">予兆の溜まり具合</param>
    internal abstract void Update(in StrikeVolume volume, float fill);

    /// <summary>
    /// 読み込み済みEffectを再生し、この表示の所有物として登録する。
    /// </summary>
    /// <param name="path">Effectの参照</param>
    /// <returns>表示が所有するInstance</returns>
    protected EffekseerInstance Create(string path) {

        EffekseerInstance instance = Owner.AssetManager.LoadEffekseer(path).Play(Owner.Position, Vector3.Zero, Vector3.One, 1.0f);
        _instances.Add(instance);
        return instance;

    }
    /// <summary>
    /// 共有Materialから床の投影を作る。
    /// </summary>
    /// <param name="path">MaterialのPack内参照</param>
    /// <returns>この表示が解除する投影</returns>
    protected Decal CreateDecal(string path) {

        Decal decal = Owner.CreateAreaDecal(Owner.AssetManager.LoadMaterial(path));
        decal.NormalThreshold = Settings.NormalThreshold;
        _decals.Add(decal);
        return decal;

    }
    /// <summary>
    /// 判定の水平位置と高さ上限に投影箱を合わせる。
    /// </summary>
    /// <param name="decal">更新する表示</param>
    /// <param name="position">床用Offsetを含む判定の水平中心</param>
    /// <param name="yaw">水平回転角</param>
    /// <param name="width">横幅</param>
    /// <param name="length">奥行き</param>
    protected void Place(Decal decal, Vector3 position, float yaw, float width, float length) {

        // 上端は足元基準の実際の命中上限、下端だけ床の誤差分を下げる。
        float originY = position.Y - Settings.FloorOffset;
        float height = Math.Max(Definition.MaxHeight + Definition.DepthBelow + Settings.FloorOffset, 0.001f);
        decal.Transform.Position[0] = position.X;
        decal.Transform.Position[1] = originY + Definition.MaxHeight - height * 0.5f;
        decal.Transform.Position[2] = position.Z;
        decal.Transform.Rotation[1] = yaw;
        decal.Transform.Scale[0] = Math.Max(width, 0.001f);
        decal.Transform.Scale[1] = height;
        decal.Transform.Scale[2] = Math.Max(length, 0.001f);

    }

}

/// <summary>
/// 半径1mの境界と円の内側を、判定半径へ拡大する。
/// </summary>
internal class CircleAreaVisual : BossAreaVisual {

    /// <summary>
    /// 固定した危険範囲の境界を保持する。
    /// </summary>
    private readonly Decal _outline;
    /// <summary>
    /// 攻撃まで溜まる内側を保持する。強調する範囲では同じ塗りを重ねて濃くする。
    /// </summary>
    private readonly Decal[] _fills;

    /// <summary>
    /// 円の境界と内側を準備する。
    /// </summary>
    /// <param name="owner">所有者</param>
    /// <param name="strike">判定の設定</param>
    /// <param name="style">Effectの参照</param>
    internal CircleAreaVisual(BossController owner, StrikeTimelineEvent strike, BossAreaStyle style) : base(owner, strike) {

        try {

            _outline = CreateDecal(style.OutlineMaterial);
            _fills = Enumerable.Range(0, Math.Max(1, strike.FillLayers)).Select(_ => CreateDecal(style.FillMaterial)).ToArray();

        }
        catch {

            Dispose();
            throw;

        }

    }
    /// <summary>
    /// 境界は判定半径で保ち、内側だけを攻撃の時刻まで溜める。
    /// </summary>
    /// <param name="volume">判定の位置・向き</param>
    /// <param name="fill">攻撃までの進行度</param>
    internal override void Update(in StrikeVolume volume, float fill) {

        Vector3 position = volume.Origin + Vector3.UnitY * Settings.FloorOffset;
        float inner = Settings.MinimumFill + (1.0f - Settings.MinimumFill) * fill;
        Place(_outline, position, GameMath.YawDegreesOf(volume.Forward), Definition.Radius * 2, Definition.Radius * 2);
        foreach (Decal layer in _fills) {

            Place(layer, position, GameMath.YawDegreesOf(volume.Forward), Definition.Radius * 2 * inner, Definition.Radius * 2 * inner);

        }

    }

}

/// <summary>
/// 幅1m・長さ1mの床表示を、判定の帯の中心へ置く。
/// </summary>
internal sealed class LineAreaVisual : BossAreaVisual {

    /// <summary>
    /// 判定の境界を保持する。
    /// </summary>
    private readonly Decal _outline;
    /// <summary>
    /// 溜まる内側を保持する。
    /// </summary>
    private readonly Decal _fill;

    /// <summary>
    /// 帯の境界と内側を準備する。
    /// </summary>
    /// <param name="owner">所有者</param>
    /// <param name="strike">判定の設定</param>
    /// <param name="style">Effect参照</param>
    internal LineAreaVisual(BossController owner, StrikeTimelineEvent strike, BossAreaStyle style) : base(owner, strike) {

        try {

            _outline = CreateDecal(style.OutlineMaterial);
            _fill = CreateDecal(style.FillMaterial);

        }
        catch {

            Dispose();
            throw;

        }

    }
    /// <summary>
    /// 判定の開始点から半分前へ置く。塗りの長さは全長に保ち、幅だけを中央から左右へ広げる。
    /// </summary>
    /// <param name="volume">判定の位置・向き</param>
    /// <param name="fill">攻撃までの進行度</param>
    internal override void Update(in StrikeVolume volume, float fill) {

        float length = Definition.Grow ? Math.Max(Definition.Length * volume.Progress, 0.01f) : Definition.Length;
        Vector3 center = volume.Origin + volume.Forward * (length * 0.5f);
        UpdateRectangle(center, volume.Forward, Definition.Width, length, fill);

    }
    /// <summary>
    /// 渡された矩形の中心と寸法を、床の表示へ反映する。
    /// </summary>
    /// <param name="center">矩形の中心の足元</param>
    /// <param name="forward">矩形の正面方向</param>
    /// <param name="width">矩形の幅</param>
    /// <param name="length">矩形の奥行き</param>
    /// <param name="fill">内側を塗る割合</param>
    internal void UpdateRectangle(Vector3 center, Vector3 forward, float width, float length, float fill) {

        Vector3 position = center + Vector3.UnitY * Settings.FloorOffset;
        float inner = Settings.MinimumFill + (1.0f - Settings.MinimumFill) * fill;
        float yaw = GameMath.YawDegreesOf(forward);
        Place(_outline, position, yaw, width, length);
        Place(_fill, position, yaw, width * inner, length);

    }

}

/// <summary>
/// 輪の位置を判定の進行度から求め、帯の厚みを変えずに外へ進める。
/// </summary>
internal sealed class RingAreaVisual : BossAreaVisual {

    /// <summary>
    /// 輪を構成する表示片を保持する。
    /// </summary>
    private readonly EffekseerInstance[] _segments;

    /// <summary>
    /// 輪の表示片を一度だけ準備する。
    /// </summary>
    /// <param name="owner">所有者</param>
    /// <param name="strike">判定の設定</param>
    /// <param name="style">表示片のEffect参照</param>
    internal RingAreaVisual(BossController owner, StrikeTimelineEvent strike, BossAreaStyle style) : base(owner, strike) {

        // 壁のEffectがまだ無い間は、代わりの帯を使う。
        string effect = Owner.AssetManager.HasEffekseer(style.OutlineEffect) || style.FallbackEffect.Length == 0 ? style.OutlineEffect : style.FallbackEffect;
        _segments = Enumerable.Range(0, Settings.RingSegments).Select(_ => Create(effect)).ToArray();

    }
    /// <summary>
    /// 判定と同じ線形の半径で帯を動かす。予兆では最大範囲の輪を示す。
    /// </summary>
    /// <param name="volume">判定と共通の進行度</param>
    /// <param name="fill">表示の溜まり具合</param>
    internal override void Update(in StrikeVolume volume, float fill) {

        float radius = Definition.StartRadius + (Definition.Radius - Definition.StartRadius) * volume.Progress;
        float step = MathF.Tau / _segments.Length;
        float chord = 2.0f * (radius + Definition.Thickness * 0.5f) * MathF.Tan(step * 0.5f);
        for (int index = 0; index < _segments.Length; ++index) {

            float angle = index * step;
            Vector3 radial = new(MathF.Sin(angle), 0.0f, MathF.Cos(angle));
            _segments[index].SetPosition(volume.Origin + radial * radius + Vector3.UnitY * Settings.FloorOffset);
            _segments[index].SetRotation(new Vector3(0.0f, GameMath.RadiansToDegrees(angle), 0.0f));
            _segments[index].SetScale(new Vector3(chord, 1.0f, Definition.Thickness));

        }

    }

}

/// <summary>
/// 判定の最大の広がり（半径）を、薄い円の境界だけで示す。広がる輪が通る範囲を、予兆の段階で見せるために使う。
/// </summary>
internal sealed class ZoneAreaVisual : BossAreaVisual {

    /// <summary>
    /// 範囲の境界を保持する。
    /// </summary>
    private readonly Decal _outline;

    /// <summary>
    /// 範囲の境界を準備する。
    /// </summary>
    /// <param name="owner">所有者</param>
    /// <param name="strike">判定の設定</param>
    /// <param name="style">境界のEffect参照を持つ設定</param>
    internal ZoneAreaVisual(BossController owner, StrikeTimelineEvent strike, BossAreaStyle style) : base(owner, strike) {

        _outline = CreateDecal(style.OutlineMaterial);

    }
    /// <summary>
    /// 判定の中心に、最大半径の境界を置く。溜まり具合では変えない。
    /// </summary>
    /// <param name="volume">判定の位置・向き</param>
    /// <param name="fill">攻撃までの進行度（未使用）</param>
    internal override void Update(in StrikeVolume volume, float fill) {

        Place(_outline, volume.Origin + Vector3.UnitY * Settings.FloorOffset, GameMath.YawDegreesOf(volume.Forward),
            Definition.Radius * 2, Definition.Radius * 2);

    }

}
