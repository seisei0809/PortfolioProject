using Seisei3DActionGame.Data;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// PlayerとEnemyで共通のCharacter調整値。各Profile JSONの "character" に書き、SceneにはProfileのPathだけを置く。
/// </summary>
public sealed class CharacterSettings : IValidatable {

    /// <summary>
    /// Clipごとの音の接続を取得または設定する。省略時は専用の音を追加しない。
    /// </summary>
    public AnimationSoundSettings? AnimationSounds { get; set; }
    /// <summary>
    /// キャラクターで共用する足音の設定を取得する。足音部品がない相手では省略できる。
    /// </summary>
    public FootstepSettings? Footsteps { get; set; }
    /// <summary>
    /// 同士討ちを防ぐ陣営番号を取得または設定する。
    /// </summary>
    public int Team { get; set; }
    /// <summary>
    /// 被弾時に再生する音の登録名を取得または設定する。
    /// </summary>
    public string DamageSound { get; set; } = "damage";
    /// <summary>
    /// 最大HPを取得または設定する。
    /// </summary>
    public float MaximumHealth { get; set; } = 100.0f;
    /// <summary>
    /// Modelの見た目の正面と論理ForwardのYaw差（度）を取得または設定する。
    /// </summary>
    public float ModelForwardOffset { get; set; }
    /// <summary>
    /// AIや配置計算用のArena半径（m）を取得または設定する。水平移動の座標制限には使わない。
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
    /// 地形との重なりを水平に解消するかを取得または設定する。
    /// </summary>
    public bool RecoverWallPenetration { get; set; }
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
    /// trueなら他のキャラクターの体に押されない（PhysXのKinematicと同じ考え方）。重なった相手が全量を押し戻す。
    /// </summary>
    public bool Kinematic { get; set; }
    /// <summary>
    /// 攻撃用Triggerの事前確保設定を取得または設定する。
    /// </summary>
    public CombatColliderSettings CombatColliders { get; set; } = new();
    /// <summary>
    /// 数値の範囲を検証する。
    /// </summary>
    /// <param name = "logicalPath">エラー表示用のPack内Path</param>
    public void Validate(string logicalPath) {

        AnimationSounds?.Validate(logicalPath + ".animationSounds");
        Footsteps?.Validate(logicalPath + ".footsteps");

        CombatColliders.Validate(logicalPath);
        SettingsValidation.Number(MaximumHealth, $"{logicalPath}.{nameof(MaximumHealth)}", 0.0f, float.PositiveInfinity, false);
        SettingsValidation.Finite(ModelForwardOffset, $"{logicalPath}.{nameof(ModelForwardOffset)}");
        SettingsValidation.Finite(ArenaRadius, $"{logicalPath}.{nameof(ArenaRadius)}");
        SettingsValidation.Number(Gravity, $"{logicalPath}.{nameof(Gravity)}");
        SettingsValidation.Finite(FootOffset, $"{logicalPath}.{nameof(FootOffset)}");
        SettingsValidation.Finite(AimHeight, $"{logicalPath}.{nameof(AimHeight)}");
        SettingsValidation.Number(BodyRadius, $"{logicalPath}.{nameof(BodyRadius)}");
        SettingsValidation.Finite(HurtboxHeight, $"{logicalPath}.{nameof(HurtboxHeight)}");
        SettingsValidation.Finite(HitboxHeight, $"{logicalPath}.{nameof(HitboxHeight)}");
        SettingsValidation.Number(HitboxForward, $"{logicalPath}.{nameof(HitboxForward)}");
        SettingsValidation.Number(GroundSnapDistance, $"{logicalPath}.{nameof(GroundSnapDistance)}");
        SettingsValidation.Number(ProbeStartHeight, $"{logicalPath}.{nameof(ProbeStartHeight)}", 0.0f, float.PositiveInfinity, false);
        SettingsValidation.Number(BodyPushRatio, $"{logicalPath}.{nameof(BodyPushRatio)}", 0.0f, 1.0f);
        SettingsValidation.Text(TimeGroup, $"{logicalPath}.{nameof(TimeGroup)}");
        SettingsValidation.Text(DamageSound, $"{logicalPath}.{nameof(DamageSound)}");

    }

}
