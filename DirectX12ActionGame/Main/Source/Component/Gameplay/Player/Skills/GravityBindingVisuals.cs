using System.Numerics;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 可変半径の領域を、床と頭上の魔法陣・上から降りる圧力の帯で表示する。
/// </summary>
internal sealed class GravityBindingVisuals {

    /// <summary>
    /// 半径と圧力の高さ・周期を保持する。
    /// </summary>
    private readonly GravityBindingSettings _settings;
    /// <summary>
    /// 床に配置する境界と収縮する輪を保持する。
    /// </summary>
    private readonly IReadOnlyList<SkillVisual> _floor;
    /// <summary>
    /// 半径方向へ分けて配置する圧力の帯を保持する。
    /// </summary>
    private readonly IReadOnlyList<SkillVisual> _pressure;
    /// <summary>
    /// 頭上に固定する魔法陣を保持する。
    /// </summary>
    private readonly IReadOnlyList<SkillVisual> _ceiling;
    /// <summary>
    /// 領域の固定中心を保持する。
    /// </summary>
    private Vector3 _center;
    /// <summary>
    /// 初回の押し込み完了を通知したかを保持する。
    /// </summary>
    private bool _pressed;

    /// <summary>
    /// スキルの設定と登録済み表示プールから描画層を解決する。
    /// </summary>
    /// <param name="skill">検証済みスキル設定</param>
    /// <param name="visuals">Sceneの表示プール</param>
    internal GravityBindingVisuals(BlackHoleSkillSettings skill, SkillVisualResolver visuals) {

        _settings = skill.JustDodgeGravity;
        _floor = visuals.Get(skill.VisualGroups[PlayerKeys.VisualGroup.Gravity]);
        _pressure = visuals.Get(skill.VisualGroups[PlayerKeys.VisualGroup.GravityPressure]);
        _ceiling = visuals.Get(skill.VisualGroups[PlayerKeys.VisualGroup.GravityCeiling]);

    }
    /// <summary>
    /// 同じ半径を床・頭上・圧力の配置へ反映して表示を始める。
    /// </summary>
    /// <param name="center">成立地点の足元</param>
    internal void Show(Vector3 center) {

        SettingsValidation.Require(_floor.Count > 0 && _ceiling.Count > 0 && _pressure.Count >= _settings.PressureLayers, "blackHole.gravity", "floor / ceiling and pressure layer pool required");
        _center = center + Vector3.UnitY * _settings.VisualHeight;
        _pressed = false;
        foreach (SkillVisual visual in _floor) {

            visual.SetScale(_settings.Radius);
            visual.Show(_center);

        }

        foreach (SkillVisual visual in _ceiling) {

            visual.SetScale(_settings.Radius);
            visual.Show(_center + Vector3.UnitY * _settings.PressureHeight);

        }

        // 同じ面積ごとに半径を分け、外周だけでなく領域全体へ圧力を分散する。
        for (int index = 0; index < _settings.PressureLayers; ++index) {

            float radiusRatio = MathF.Sqrt((index + 0.5f) / _settings.PressureLayers);
            _pressure[index].SetScale(_settings.Radius * radiusRatio);
            _pressure[index].Show(PressurePosition(0, index));

        }

    }
    /// <summary>
    /// 初回だけ圧力面を押し下げ、その後は再浮上させず床で押さえ続ける。
    /// </summary>
    /// <param name="elapsed">展開からの実時間</param>
    /// <returns>新しい押し込みが床へ到達したか</returns>
    internal bool Update(float elapsed) {

        for (int index = 0; index < _settings.PressureLayers; ++index) {

            SkillVisual visual = _pressure[index];
            visual.MoveTo(PressurePosition(elapsed, index));

        }

        bool arrived = !_pressed && elapsed >= _settings.PressureSettleSeconds;
        _pressed |= arrived;
        return arrived;

    }
    /// <summary>
    /// 全描画層をその場で非表示にする。
    /// </summary>
    internal void Hide() {

        foreach (SkillVisual visual in _floor.Concat(_pressure).Concat(_ceiling)) {

            visual.Hide();

        }

    }

    /// <summary>
    /// 最初だけ加速して押し下げ、期限まで床で保持する圧力面の位置を求める。
    /// </summary>
    /// <param name="elapsed">展開からの実時間</param>
    /// <param name="index">圧力層の番号</param>
    /// <returns>圧力面の中心位置</returns>
    private Vector3 PressurePosition(float elapsed, int index) {

        float fall = Math.Clamp(elapsed / _settings.PressureSettleSeconds, 0, 1);
        float layerHeight = _settings.PressureThickness * index / (_settings.PressureLayers - 1);
        return _center + Vector3.UnitY * (_settings.PressureHeight * (1 - fall * fall) + layerHeight);

    }

}
