using System.Numerics;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 演出が同じ妖精の位置だけを一時的に所有する権利。再戦などで失効した後に操作しても何も変わらない。
/// </summary>
internal sealed class FairyCinematicFlight : IDisposable {

    /// <summary>
    /// 所有する妖精を保持する。
    /// </summary>
    private readonly FairyCompanion _owner;

    /// <summary>
    /// 同じ個体の現在のWorld位置を取得する。
    /// </summary>
    internal Vector3 Position => _owner.Position;
    /// <summary>
    /// 制御を取得した妖精を受け取る。
    /// </summary>
    /// <param name = "owner">制御を取得した妖精</param>
    internal FairyCinematicFlight(FairyCompanion owner) {

        _owner = owner;

    }

    /// <summary>
    /// 所有している場合だけ、通常の周回へ現在位置から戻す。二重返却は無視する。
    /// </summary>
    public void Dispose() {

        if (_owner.OwnsCinematic(this)) {

            _owner.ReleaseCinematic();

        }

    }

    /// <summary>
    /// 所有している間だけ位置を反映し、Emitterを同じ個体へ追従させる。
    /// </summary>
    /// <param name = "position">有限のWorld位置</param>
    internal void MoveTo(Vector3 position) {

        if (!float.IsFinite(position.X) || !float.IsFinite(position.Y) || !float.IsFinite(position.Z)) {

            throw new ArgumentOutOfRangeException(nameof(position), "指定された値が許容範囲外です。");

        }

        if (!_owner.OwnsCinematic(this)) {

            return;

        }

        _owner.WriteCinematicPosition(position);

    }

}
