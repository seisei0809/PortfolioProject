using System.Numerics;
using Seisei3DActionGame.Framework;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 入力と先行入力を一度だけ読み、空中の使用履歴で入力を選別する。
/// </summary>
internal sealed class PlayerInputReader {

    /// <summary>
    /// 移動を入力として扱う下限を保持する。
    /// </summary>
    private readonly float _idleThreshold;
    /// <summary>
    /// 解決済み強攻撃Actionを保持する。
    /// </summary>
    private readonly InputAction _heavyAction;
    /// <summary>
    /// 解決済みジャンプActionを保持する。
    /// </summary>
    private readonly InputAction _jumpAction;
    /// <summary>
    /// 再Captureに使ったClickを攻撃へ渡さないためのMouse管理部品を保持する。
    /// </summary>
    private readonly MouseController? _mouseController;
    /// <summary>
    /// 解決済み移動Actionを保持する。
    /// </summary>
    private readonly InputAction _moveAction;
    /// <summary>
    /// 解決済み攻撃Actionを保持する。
    /// </summary>
    private readonly InputAction _attackAction;
    /// <summary>
    /// 解決済み回避Actionを保持する。
    /// </summary>
    private readonly InputAction _dodgeAction;
    /// <summary>
    /// 解決済みLock-on Actionを保持する。
    /// </summary>
    private readonly InputAction _lockOnAction;
    /// <summary>
    /// 解決済みスキルActionを保持する。
    /// </summary>
    private readonly InputAction _skillAction;
    /// <summary>
    /// 属性を切り替えるActionを、属性ごとに保持する。
    /// </summary>
    private readonly Dictionary<string, InputAction> _elementActions = [];
    /// <summary>
    /// キーボードから有効な移動入力があるかを保持する。
    /// </summary>
    private bool _keyboardMovement;
    /// <summary>
    /// キーボードの回避Actionを保持しているかを保持する。
    /// </summary>
    private bool _keyboardDodgeHeld;
    /// <summary>
    /// 成立した回避からキーを離すまでのダッシュ許可を保持する。
    /// </summary>
    private bool _keyboardSprintArmed;

    /// <summary>
    /// 強攻撃ボタンの保持を取得する。
    /// </summary>
    public bool IsHeavyHeld => _heavyAction.IsPressed();
    /// <summary>
    /// スキルボタンの保持を取得する。
    /// </summary>
    public bool IsSkillHeld => _skillAction.IsPressed();
    /// <summary>
    /// このFrameの移動意図を取得する。
    /// </summary>
    public Vector3 MoveInput { get; set; }
    /// <summary>
    /// キーボードは回避後の保持中だけ、ゲームパッドは従来どおり走れることを取得する。
    /// </summary>
    public bool AllowsRun => !_keyboardMovement || _keyboardSprintArmed;
    /// <summary>
    /// 着地の硬直を解除する入力があるかを取得する。
    /// </summary>
    public bool HasMovementActionInput => MoveInput.Length() > _idleThreshold || JumpBuffer.IsPending || AttackBuffer.IsPending || HeavyBuffer.IsPending || DodgeBuffer.IsPending || SkillBuffer.IsPending;

    /// <summary>
    /// 攻撃の先行入力を保持する。
    /// </summary>
    internal InputBuffer AttackBuffer { get; }
    /// <summary>
    /// 回避の先行入力を保持する。
    /// </summary>
    internal InputBuffer DodgeBuffer { get; }
    /// <summary>
    /// スキルの先行入力を保持する。
    /// </summary>
    internal InputBuffer SkillBuffer { get; }
    /// <summary>
    /// 強攻撃の先行入力を保持する。
    /// </summary>
    internal InputBuffer HeavyBuffer { get; }
    /// <summary>
    /// ジャンプの先行入力を保持する。
    /// </summary>
    internal InputBuffer JumpBuffer { get; }
    /// <summary>
    /// 解決済みのActionと先行入力を構築する。
    /// </summary>
    /// <param name = "profile">検証済みPlayer Profile</param>
    /// <param name = "input">移動意図と先行入力を読み取る契約</param>
    /// <param name = "mouse">Mouse入力を読むScene内の取得口</param>
    internal PlayerInputReader(PlayerProfile profile, Input input, MouseController? mouse) {

        _idleThreshold = profile.Movement.IdleThreshold;
        InputActionMap map = input.GetActionMap(profile.Input.ActionMap);
        _moveAction = map.GetAction(profile.Input.Move);
        _attackAction = map.GetAction(profile.Input.Attack);
        _heavyAction = map.GetAction(profile.Input.HeavyAttack);
        _jumpAction = map.GetAction(profile.Input.Jump);
        _dodgeAction = map.GetAction(profile.Input.Dodge);
        _lockOnAction = map.GetAction(profile.Input.LockOn);
        _skillAction = map.GetAction(profile.Input.Skill);
        foreach (ElementDefinition definition in profile.Elements) {

            _elementActions.Add(definition.Id, map.GetAction(definition.InputAction));

        }

        AttackBuffer = new InputBuffer(profile.Input.BufferSeconds);
        DodgeBuffer = new InputBuffer(profile.Input.BufferSeconds);
        SkillBuffer = new InputBuffer(profile.Input.BufferSeconds);
        HeavyBuffer = new InputBuffer(profile.Input.BufferSeconds);
        JumpBuffer = new InputBuffer(profile.Input.BufferSeconds);
        _mouseController = mouse;

    }

    /// <summary>
    /// 回避の先行入力を消費する。
    /// </summary>
    /// <returns>入力があったか</returns>
    public bool ConsumeDodge() => DodgeBuffer.TryConsume();
    /// <summary>
    /// スキルの先行入力を消費する。
    /// </summary>
    /// <returns>入力があったか</returns>
    public bool ConsumeSkill() => SkillBuffer.TryConsume();
    /// <summary>
    /// ジャンプの先行入力を消費する。
    /// </summary>
    /// <returns>入力があったか</returns>
    public bool ConsumeJump() => JumpBuffer.TryConsume();

    /// <summary>
    /// 入力Deviceを行動意図と先行入力に変換する。
    /// </summary>
    /// <param name = "profile">検証済みPlayer Profile</param>
    /// <param name = "airborne">ジャンプごとの空中コンボ・回避の使用履歴</param>
    /// <param name = "skillAllowedInAir">SkillAllowedInAir</param>
    /// <param name = "viewForward">入力方向の基準となるCamera正面</param>
    /// <param name = "includeGameplayMouse">IncludeGameplayMouse</param>
    /// <param name = "deltaSeconds">このFrameで進める実時間の秒数</param>
    /// <returns>Readの処理結果</returns>
    internal PlayerInputSnapshot Read(PlayerProfile profile, PlayerAirborne airborne, bool skillAllowedInAir, Vector3 viewForward, bool includeGameplayMouse, float deltaSeconds) {

        MoveInput = CharacterMotor.CameraRelative(_moveAction.ReadValue<Vector2>(), viewForward);
        // 接続中のDeviceや案内表示ではなく、実際に有効なKeyboard Bindingを読む。
        _keyboardMovement = _moveAction.ReadVector2(InputDevice.Keyboard).LengthSquared() > _idleThreshold * _idleThreshold;
        _keyboardDodgeHeld = _dodgeAction.IsPressed(InputDevice.Keyboard);
        if (!_keyboardDodgeHeld) {

            _keyboardSprintArmed = false;

        }

        bool includeMouse = _mouseController?.AllowsGameplayMouse ?? includeGameplayMouse;
        AttackBuffer.Update(_attackAction.WasPressedThisFrame(includeMouse), deltaSeconds);
        HeavyBuffer.Update(_heavyAction.WasPressedThisFrame(includeMouse), deltaSeconds);
        JumpBuffer.Update(_jumpAction.WasPressedThisFrame(), deltaSeconds);
        DodgeBuffer.Update(_dodgeAction.WasPressedThisFrame(), deltaSeconds);
        SkillBuffer.Update(_skillAction.WasPressedThisFrame(), deltaSeconds);
        if (airborne.Active) {

            // 空中でも回避は使えるが、そのジャンプの回数を使い切ったら先行入力を捨てる。スキルは空中で許可された属性だけ残す。
            if (!airborne.CanDodge(profile.Jump.AirDodgesPerJump)) {

                DodgeBuffer.Clear();

            }

            if (!skillAllowedInAir) {

                SkillBuffer.Clear();

            }

            if (airborne.PlatformActive) {

                JumpBuffer.Clear();

            }

            // 足場が回避用でも、終わった空中コンボの先行入力は次のジャンプや着地へ持ち越さない。
            if (airborne.ComboUsed && !airborne.ComboActive) {

                AttackBuffer.Clear();
                HeavyBuffer.Clear();

            }

        }

        bool lockOn = _lockOnAction.WasPressedThisFrame(includeMouse);
        string? element = _elementActions.LastOrDefault(pair => pair.Value.WasPressedThisFrame()).Key;
        return new PlayerInputSnapshot(MoveInput, lockOn, element);

    }
    /// <summary>
    /// 実際に回避へ入ったときだけ、保持中のキーボード回避Actionからダッシュを許可する。
    /// </summary>
    internal void OnDodgeStarted() => _keyboardSprintArmed = _keyboardDodgeHeld;
    /// <summary>
    /// 先行入力と回避後のダッシュ許可をすべて消す。
    /// </summary>
    internal void Clear() {

        AttackBuffer.Clear();
        HeavyBuffer.Clear();
        DodgeBuffer.Clear();
        SkillBuffer.Clear();
        JumpBuffer.Clear();
        _keyboardSprintArmed = false;
        _keyboardDodgeHeld = false;
        _keyboardMovement = false;

    }

}
