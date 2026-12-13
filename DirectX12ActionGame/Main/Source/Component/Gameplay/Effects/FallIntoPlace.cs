using System.Numerics;
using Seisei3DActionGame.Framework;
using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 有効になった時、Sceneの位置の真上から落ちてきて、元の位置で止まる。落ちた瞬間に指定の場所へエフェクトと音を出す。
/// 当たり判定は動かさない物を別に置く。
/// </summary>
[SceneComponent("FallIntoPlace")]
public sealed class FallIntoPlace : Component {

    /// <summary>
    /// 落ち始める高さ（m）を保持する。
    /// </summary>
    [SerializeField]
    private float height = 60.0f;
    /// <summary>
    /// 有効になってから落ち始めるまでの秒数を保持する。
    /// </summary>
    [SerializeField]
    private float delaySeconds = 0.0f;
    /// <summary>
    /// 落ち切るまでの秒数を保持する。
    /// </summary>
    [SerializeField]
    private float fallSeconds = 0.8f;
    /// <summary>
    /// 落ちた瞬間に出すエフェクトのPathを保持する。空文字なら出さない。
    /// </summary>
    [SerializeField]
    private string impactEffect = string.Empty;
    /// <summary>
    /// エフェクトを出す場所（元の位置からのずれ）をX,Y,Zの順に並べて保持する。
    /// </summary>
    [SerializeField]
    private float[] impactPoints = [];
    /// <summary>
    /// 出すエフェクトの大きさの倍率を保持する。
    /// </summary>
    [SerializeField]
    private float impactScale = 1.0f;
    /// <summary>
    /// 落ちた瞬間に鳴らす音を保持する。空文字なら鳴らさない。
    /// </summary>
    [SerializeField]
    private string impactSound = string.Empty;
    /// <summary>
    /// エフェクトの再生口を保持する。
    /// </summary>
    [SerializeField]
    private GameObject? effects = null;

    /// <summary>
    /// エフェクトの再生口を保持する。指定がなければnull。
    /// </summary>
    private EffekseerSpawner? _spawner;
    /// <summary>
    /// 止まる位置を保持する。
    /// </summary>
    private Vector3 _rest;
    /// <summary>
    /// 有効になってからの秒数を保持する。
    /// </summary>
    private float _elapsed;
    /// <summary>
    /// 落ちている途中かを保持する。
    /// </summary>
    private bool _falling;

    /// <summary>
    /// 設定を検証し、止まる位置を控える。
    /// </summary>
    public override void Start() {

        SettingsValidation.Number(height, "FallIntoPlace.height", 0.0f);
        SettingsValidation.Number(delaySeconds, "FallIntoPlace.delaySeconds", 0.0f);
        SettingsValidation.Number(fallSeconds, "FallIntoPlace.fallSeconds", 0.0f, inclusiveMinimum: false);
        SettingsValidation.Require(impactPoints.Length % 3 == 0, "FallIntoPlace.impactPoints", "X,Y,Zの3個ずつ並べてください。");
        _spawner = effects?.RequireComponent<EffekseerSpawner>("FallIntoPlace.effectsにはEffekseerSpawnerが必要です。");
        _rest = GameObject.Transform.GetPosition();

    }
    /// <summary>
    /// 落下を進める。
    /// </summary>
    /// <param name="deltaSeconds">経過秒数</param>
    public override void Update(float deltaSeconds) {

        if (!_falling || deltaSeconds <= 0.0f) {

            return;

        }

        _elapsed += deltaSeconds;
        float ratio = Math.Clamp((_elapsed - delaySeconds) / fallSeconds, 0.0f, 1.0f);
        Place(_rest + Vector3.UnitY * (height * (1.0f - ratio * ratio)));
        if (ratio < 1.0f) {

            return;

        }

        _falling = false;
        for (int index = 0; index < impactPoints.Length && impactEffect.Length > 0; index += 3) {

            Vector3 at = _rest + new Vector3(impactPoints[index], impactPoints[index + 1], impactPoints[index + 2]);
            _spawner?.Spawn(new EffekseerSpawnRequest { Effect = impactEffect, Position = at, Scale = impactScale });

        }

        if (impactSound.Length > 0) {

            Context.Sounds?.Play(impactSound, _rest);

        }

    }

    /// <summary>
    /// 有効になった時は上へ置いて落下を始め、無効になった時は元の位置へ戻す。
    /// </summary>
    /// <param name="active">有効か</param>
    protected override void OnActiveStateChanged(bool active) {

        _falling = active;
        _elapsed = 0.0f;
        Place(active ? _rest + Vector3.UnitY * height : _rest);

    }

    /// <summary>
    /// 位置を反映する。
    /// </summary>
    /// <param name="position">World位置</param>
    private void Place(Vector3 position) => GameObject.Transform.Position = [position.X, position.Y, position.Z];

}
