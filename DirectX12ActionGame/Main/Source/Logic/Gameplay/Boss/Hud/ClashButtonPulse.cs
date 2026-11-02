namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// ボタンを押した時の大きさの反応。押し込んで小さくなり、跳ね返って大きくなり、元の大きさへ戻る。
/// </summary>
/// <param name="ShrinkScale">押した瞬間の大きさの倍率</param>
/// <param name="OvershootScale">跳ね返りの最大の倍率</param>
/// <param name="OvershootSeconds">跳ね返りに達するまでの秒数</param>
/// <param name="SettleSeconds">元の大きさへ戻り終わるまでの秒数</param>
internal readonly record struct ClashButtonPulseSettings(float ShrinkScale, float OvershootScale,
    float OvershootSeconds, float SettleSeconds);

/// <summary>
/// 押した時の大きさの反応の時間を持つ。押すたびに経過を0へ戻し、倍率を返す。
/// </summary>
internal sealed class ClashButtonPulse {

    /// <summary>
    /// 反応の倍率と時間の設定を保持する。
    /// </summary>
    private readonly ClashButtonPulseSettings _settings;
    /// <summary>
    /// 押してからの秒数を保持する。押していない時は元の大きさを保つ長さにする。
    /// </summary>
    private float _age;

    /// <summary>
    /// 倍率と時間の設定を受け取る。
    /// </summary>
    /// <param name="settings">反応の倍率と時間</param>
    internal ClashButtonPulse(ClashButtonPulseSettings settings) {

        _settings = settings;
        _age = float.MaxValue;

    }
    /// <summary>
    /// 押した瞬間から反応を始める。
    /// </summary>
    internal void Press() => _age = 0.0f;
    /// <summary>
    /// 反応の経過を進める。
    /// </summary>
    /// <param name="deltaSeconds">このFrameで進める実時間の秒数</param>
    internal void Advance(float deltaSeconds) => _age += deltaSeconds;
    /// <summary>
    /// 今の経過での大きさの倍率を返す。押し込み、跳ね返り、戻りの順に直線で変わり、戻り終わると1を返す。
    /// </summary>
    /// <returns>大きさの倍率</returns>
    internal float Scale() {

        if (_age >= _settings.SettleSeconds) {

            return 1.0f;

        }

        if (_age < _settings.OvershootSeconds) {

            float t = _age / _settings.OvershootSeconds;
            return _settings.ShrinkScale + (_settings.OvershootScale - _settings.ShrinkScale) * t;

        }

        float back = (_age - _settings.OvershootSeconds) / (_settings.SettleSeconds - _settings.OvershootSeconds);
        return _settings.OvershootScale + (1.0f - _settings.OvershootScale) * back;

    }

}
