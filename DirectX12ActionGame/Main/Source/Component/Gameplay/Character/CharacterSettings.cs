using Seisei3DActionGame.Data;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// PlayerとEnemyで共通のCharacter調整値。各Profile JSONの "character" に書き、SceneにはProfileのPathだけを置く。
/// </summary>
public sealed class CharacterSettings : IValidatable {

    /// <summary>
    /// 同士討ちを防ぐ陣営番号を取得または設定する。
    /// </summary>
    public int Team { get; set; }
    /// <summary>
    /// 最大HPを取得または設定する。
    /// </summary>
    public float MaximumHealth { get; set; } = 100.0f;
    /// <summary>
    /// Modelの見た目の正面と論理ForwardのYaw差（度）を取得または設定する。
    /// </summary>
    public float ModelForwardOffset { get; set; }
    /// <summary>
    /// 水平移動を許すArena半径（m）を取得または設定する。0以下なら制限しない。
    /// </summary>
    public float ArenaRadius { get; set; }
    /// <summary>
    /// 重力加速度（m/s²）を取得または設定する。
    /// </summary>
    public float Gravity { get; set; } = 20.0f;
    /// <summary>
    /// TransformのY座標から足元までの距離（m）を取得または設定する。
    /// </summary>
    public float FootOffset { get; set; }
    /// <summary>
    /// Lock-onやCameraが狙う、足元からの高さ（m）を取得または設定する。
    /// </summary>
    public float AimHeight { get; set; } = 1.0f;
    /// <summary>
    /// 他のCharacterと重ならないように保つ体の半径（m）を取得または設定する。0なら押し合わない。
    /// </summary>
    public float BodyRadius { get; set; } = 0.3f;
    /// <summary>
    /// 足元から被弾Collider中心までの高さ（m）を取得または設定する。
    /// </summary>
    public float HurtboxHeight { get; set; } = 0.8f;
    /// <summary>
    /// 足元から攻撃Collider中心までの高さ（m）を取得または設定する。
    /// </summary>
    public float HitboxHeight { get; set; } = 0.8f;
    /// <summary>
    /// 論理Forwardへ攻撃Colliderを置く距離（m）を取得または設定する。
    /// </summary>
    public float HitboxForward { get; set; } = 0.9f;
    /// <summary>
    /// 時間倍率をまとめて掛ける時間Group名を取得または設定する。WorldTimeがGroup単位で倍率を決める。
    /// </summary>
    public string TimeGroup { get; set; } = "default";
    /// <summary>
    /// 接地中に段差やわずかな下り坂へ吸着させる最大距離（m）を取得または設定する。
    /// </summary>
    public float GroundSnapDistance { get; set; } = 0.3f;
    /// <summary>
    /// 足元のどれだけ上から地面探しのRayを撃つか（m）を取得または設定する。めり込んだ状態からでも地面を見つけられる高さにする。
    /// </summary>
    public float ProbeStartHeight { get; set; } = 0.6f;
    /// <summary>
    /// 他のCharacterと重なった時に、1フレームで押し戻す重なりの割合（0〜1）を取得または設定する。相手も同じ処理をするため、0.5で合わせて重なり分だけ離れる。
    /// </summary>
    public float BodyPushRatio { get; set; } = 0.5f;

    /// <summary>
    /// 数値の範囲を検証する。
    /// </summary>
    /// <param name = "logicalPath">エラー表示用のPack内Path</param>
    public void Validate(string logicalPath) {

        if (!float.IsFinite(MaximumHealth) || MaximumHealth <= 0.0f || !float.IsFinite(ModelForwardOffset) || !float.IsFinite(ArenaRadius) || !float.IsFinite(Gravity) || Gravity < 0.0f || !float.IsFinite(FootOffset) || !float.IsFinite(AimHeight) || !float.IsFinite(BodyRadius) || BodyRadius < 0.0f || !float.IsFinite(HurtboxHeight) || !float.IsFinite(HitboxHeight) || !float.IsFinite(HitboxForward) || HitboxForward < 0.0f || !float.IsFinite(GroundSnapDistance) || GroundSnapDistance < 0.0f || !float.IsFinite(ProbeStartHeight) || ProbeStartHeight <= 0.0f || !float.IsFinite(BodyPushRatio) || BodyPushRatio < 0.0f || BodyPushRatio > 1.0f || string.IsNullOrWhiteSpace(TimeGroup)) {

            throw new InvalidDataException($"Character settings are invalid: {logicalPath}");

        }

    }

}
