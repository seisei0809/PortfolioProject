using Seisei3DActionGame.Data;
using System.Numerics;
using Seisei3DActionGame.Assets;
using Seisei3DActionGame.Framework;
using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// Playerの部品とサービス登録を一度だけ組み立てるComposition Root。
/// </summary>
internal sealed class PlayerRuntimeBuilder {

    /// <summary>
    /// Particleを元の大きさと再生速度で出すための倍率。
    /// </summary>
    private const float UnitEffectValue = 1.0f;
    /// <summary>
    /// Playerの共通Characterを保持する。
    /// </summary>
    private Character? _actor;
    /// <summary>
    /// 検証済みPlayer Profileを保持する。
    /// </summary>
    private PlayerProfile? _profile;
    /// <summary>
    /// Engineサービスを保持する。
    /// </summary>
    private GameContext? _context;
    /// <summary>
    /// 移動基準のCamera GameObjectを保持する。
    /// </summary>
    private GameObject? _movementReference;
    /// <summary>
    /// この所有者だけの妖精とParticleプールを保持する。
    /// </summary>
    private PlayerEffectSet? _visuals;
    /// <summary>
    /// 所有者の有効状態の取得口を保持する。
    /// </summary>
    private Func<bool>? _isActive;

    /// <summary>
    /// Playerの共通Characterを指定する。
    /// </summary>
    /// <param name="value">Playerの共通Character</param>
    /// <returns>このBuilder</returns>
    internal PlayerRuntimeBuilder WithActor(Character value) {

        _actor = value;
        return this;

    }
    /// <summary>
    /// 検証済みPlayer Profileを指定する。
    /// </summary>
    /// <param name="value">検証済みPlayer Profile</param>
    /// <returns>このBuilder</returns>
    internal PlayerRuntimeBuilder WithProfile(PlayerProfile value) {

        _profile = value;
        return this;

    }
    /// <summary>
    /// Engineサービスを指定する。
    /// </summary>
    /// <param name="value">Engineサービス</param>
    /// <returns>このBuilder</returns>
    internal PlayerRuntimeBuilder WithContext(GameContext value) {

        _context = value;
        return this;

    }
    /// <summary>
    /// 移動基準のCamera GameObjectを指定する。
    /// </summary>
    /// <param name="value">移動基準のCamera GameObject</param>
    /// <returns>このBuilder</returns>
    internal PlayerRuntimeBuilder WithMovementReference(GameObject? value) {

        _movementReference = value;
        return this;

    }
    /// <summary>
    /// プレイヤーが生成した表示一式を指定する。
    /// </summary>
    /// <param name="value">この所有者だけの表示一式</param>
    /// <returns>このBuilder</returns>
    internal PlayerRuntimeBuilder WithVisuals(PlayerEffectSet value) {

        _visuals = value;
        return this;

    }
    /// <summary>
    /// 所有者の有効状態の取得口を指定する。
    /// </summary>
    /// <param name="value">所有者の有効状態の取得口</param>
    /// <returns>このBuilder</returns>
    internal PlayerRuntimeBuilder WithIsActive(Func<bool> value) {

        _isActive = value;
        return this;

    }
    /// <summary>
    /// 必須の環境を検証し、下位Builderを依存順に組み立てる。
    /// </summary>
    /// <returns>Playerが所有する完成したRuntime</returns>
    internal PlayerRuntime Build() {

        List<string> missing = [];
        if (_actor is null) {

            missing.Add("Actor");

        }

        if (_profile is null) {

            missing.Add("Profile");

        }

        if (_context is null) {

            missing.Add("Context");

        }

        if (_movementReference is null) {

            missing.Add("MovementReference");

        }

        if (_isActive is null) {

            missing.Add("IsActive");

        }

        if (missing.Count > 0) {

            throw new InvalidOperationException("PlayerRuntimeBuilderの必須設定が不足しています: " + string.Join(", ", missing));

        }

        Character actor = BuilderValidation.Required(_actor, nameof(_actor));
        PlayerProfile profile = BuilderValidation.Required(_profile, nameof(_profile));
        GameContext context = BuilderValidation.Required(_context, nameof(_context));
        GameObject movementReference = BuilderValidation.Required(_movementReference, nameof(_movementReference));
        PlayerEffectSet owned = BuilderValidation.Required(_visuals, nameof(_visuals));
        EffectSpawner effects = owned.Spawner;
        Func<bool> isActive = BuilderValidation.Required(_isActive, nameof(_isActive));
        if (movementReference?.GetComponent<Camera>() is null) {

            throw new InvalidDataException("PlayerController.movementReferenceにはCameraを持つGameObjectを指定してください。");

        }

        AssetManager assets = context.Assets;
        Scene scene = actor.Scene;
        if (!string.IsNullOrWhiteSpace(profile.JustDodge.ScreenEffect)) {

            ScreenEffectDefinition screen = DataSerializer.Load<ScreenEffectDefinition>(assets, profile.JustDodge.ScreenEffect);
            screen.Validate(profile.JustDodge.ScreenEffect);
            Material screenMaterial = assets.LoadMaterial(screen.Material);
            JustDodgeScreenValidation.Validate(screenMaterial);
            screenMaterial.PrepareForFullscreen(context.Core);

        }

        RiggedModelRenderer renderer = actor.GameObject.RequireComponent<RiggedModelRenderer>("PlayerControllerにはRiggedModelRendererが必要です。");
        ActionTimeline dodge = LoadTimeline(profile, assets, profile.Dodge);
        ActionTimeline justDodgeTimeline = LoadTimeline(profile, assets, profile.JustDodge.Timeline);
        ActionTimeline hit = LoadTimeline(profile, assets, profile.Hit);
        PlayerAnimator animator = new(renderer, profile.Animations.Idle, profile.Animations.Crossfade);
        PlayerModelGrounding grounding = new(renderer, profile.Grounding);
        PlayerMotion motion = new(actor);
        PlayerInputReader input = new PlayerInputBuilder()
            .WithProfile(profile)
            .WithInput(context.Input)
            .WithMouse(scene.GetComponents<MouseController>().FirstOrDefault())
            .Build();
        PlayerLockOn lockOn = new(profile.LockOn);
        CombatRegistry registry = CombatRegistry.For(scene);
        PlayerTargeting targeting = new PlayerTargeting.Builder()
            .WithMotion(motion)
            .WithActor(actor)
            .WithLockOn(lockOn)
            .WithRegistry(registry)
            .Build();
        PlayerCameraRig? camera = movementReference.GetComponent<PlayerCameraRig>();
        ScreenEffectController screens = context.ScreenEffects
            ?? throw new InvalidOperationException("共通の画面効果を利用できません。");
        WorldTime? world = scene.GetComponents<WorldTime>().FirstOrDefault();
        FairyCompanion[] fairies = owned.Fairies.ToArray();
        PlayerStamina stamina = new(profile.Stamina, profile.Elements.Get(profile.StartElement).Stamina);
        PlayerElementController elements = new PlayerElementController.Builder()
            .WithProfile(profile)
            .WithLoad(path => LoadTimeline(profile,
            assets, path))
            .WithFairies(fairies)
            .WithStamina(stamina)
            .Build();
        PlayerComboTracker combo = new(profile.ComboCooldownSeconds, profile.HeavyComboCooldownSeconds);
        PlayerAirborne airborne = new();
        PlayerStateLifetime lifetime = new();
        StateMachine<PlayerStateLifetime> machine = new(lifetime);
        PlayerStateFactory states = new(profile.States);
        ActionTimelinePlayer timeline = new();
        PlayerExpressionSource expressions = new(profile.Face);
        FaceController face = new(renderer, profile.Face, actor.ProfilePath);
        expressions.ExpressionRequested += face.OnExpressionRequested;
        machine.StateChanged += expressions.OnStateChanged;
        TimelineEventServices services = new() {

            Camera = camera,
            Effects = effects,
            Effekseer = scene.GetComponents<EffekseerSpawner>().FirstOrDefault(),
            Screens = screens,
            Expressions = expressions

        };
        TimelineEventDispatcher dispatcher = new(actor, services);
        SkillVisual[] visuals = owned.Visuals.ToArray();
        SkillVisual? platform = visuals.SingleOrDefault(visual => visual.Group == profile.Visuals.AirPlatformGroup);
        SkillCombat skillCombat = new(actor, targeting, registry, profile);
        SkillActions skillActions = new(states, airborne);
        SkillPresentation skillPresentation = new(actor, dispatcher, new SkillVisualResolver(visuals), effects,
            scene.GetComponents<EffekseerSpawner>().FirstOrDefault());
        PlayerSkillContext skillContext = new PlayerSkillContext.Builder()
            .WithMotion(motion)
            .WithCombat(skillCombat)
            .WithActions(skillActions)
            .WithPresentation(skillPresentation)
            .Build();
        PlayerSkills skills = new PlayerSkillsBuilder()
            .WithContext(skillContext)
            .WithSettings(profile.Skills)
            .WithElements(profile.Elements)
            .Build();
        PlayerActionContext actionContext = new PlayerActionContextBuilder()
            .WithMotion(motion)
            .WithActor(actor)
            .WithMachine(machine)
            .WithProfile(profile)
            .WithCombo(combo)
            .WithAirborne(airborne)
            .WithLockOn(lockOn)
            .WithStamina(stamina)
            .WithSkills(skills)
            .WithDodgeTimeline(dodge)
            .WithInput(input)
            .WithStateContext(lifetime)
            .WithStates(states)
            .WithPlatform(platform)
            .WithElements(elements)
            .WithRegistry(registry)
            .Build();
        PlayerActionCoordinator actions = new(actionContext);
        PlayerAttackActions attack = new PlayerAttackActions.Builder()
            .WithElements(elements)
            .WithCharge(profile.HeavyCharge)
            .WithDamage(profile.Damage)
            .WithSkills(skills)
            .WithEvents(dispatcher)
            .WithSerial(() => actions.AttackSerial)
            .Build();
        services.Fairies = new FairyAttackService.Builder()
            .WithOwner(actor)
            .WithCameraSink(camera)
            .WithEffects(effects)
            .WithFairies(fairies)
            .WithDefaultReach(profile.Fairy.Reach)
            .WithMissDistance(profile.Fairy.MissDistance)
            .WithDispatchFinal((value, target, scale, direction) => dispatcher.Dispatch(new TimelineDispatch {

                TimelineEvent = value,
                Target = target,
                OnFairyHit = null,
                EffectScale = scale,
                AttackDirection = direction

            }))
            .WithModifiers(() => attack.CreateSession(heavy: false))
            .Build();
        PlayerHeavyChargeVisuals charge = new PlayerHeavyChargeVisuals.Builder()
            .WithVisual(visuals.SingleOrDefault(visual => visual.Group == profile.Visuals.HeavyChargeGroup))
            .WithSettings(profile.HeavyCharge)
            .WithPosition(() => motion.Position)
            .WithDispatcher(dispatcher)
            .WithSpawn((path, position) => effects?.Spawn(effect: path, position: position,
                scale: UnitEffectValue, timeScale: UnitEffectValue, owner: actor))
            .Build();
        PlayerStateRegistry.Register(states, new PlayerStateServices { Motion = motion, Animator = animator,
            InputReader = input, Airborne = airborne, Targeting = targeting,
            ActionCoordinator = actions, AttackActions = attack, HeavyChargeVisuals = charge,
            AttackSteering = new PlayerAttackSteering(motion, input, targeting, profile.Movement, profile.Jump),
            ActionTimelinePlayer = timeline, TimelineEventDispatcher = dispatcher, MovementSettings = profile.Movement,
            AnimationSettings = profile.Animations, JumpSettings = profile.Jump,
            HitReactionSettings = profile.HitReaction, HeavyChargeSettings = profile.HeavyCharge, Stamina = stamina, });
        states.Seal();
        PlayerDeadState dead = states.Create<PlayerDeadState>();
        JustDodgeActivity activity = new JustDodgeActivity.Builder()
            .WithSettings(profile.JustDodge)
            .WithWorld(world)
            .WithScreens(screens)
            .WithIsAlive(() => actor.IsAlive)
            .Build();
        Func<bool> active = () => isActive() && activity.Active;
        AfterimageTrail afterimages = new AfterimageTrail.Builder()
            .WithSource(renderer)
            .WithSettings(profile.JustDodge.Afterimage)
            .WithIsActive(active)
            .WithMaterial(assets.LoadMaterial(profile.JustDodge.Afterimage.Material))
            .WithCanCapture(() => animator.CurrentClip != profile.Animations.Idle)
            .Build();
        FocusTargetController focus = new FocusTargetController.Builder()
            .WithTargets(() => registry.Characters.OfType<IFocusTarget>())
            .WithOwner(actor)
            .WithLocked(() => lockOn.Target?.Character)
            .WithIsActive(active)
            .WithSettings(profile.JustDodge.Focus)
            .WithMaterials(profile.JustDodge.Focus.Appearances.ToDictionary(pair => pair.Key,
            pair => assets.LoadMaterial(pair.Value.OverlayMaterial)))
            .Build();
        TimeStopStageEffect stage = new TimeStopStageEffect.Builder()
            .WithSettings(profile.JustDodge.Stage)
            .WithAssets(assets)
            .WithCore(context.Core)
            .WithIsActive(active)
            .Build();
        PlayerPresentation presentation = new PlayerPresentation.Builder()
            .WithFace(face)
            .WithExpressions(expressions)
            .WithAfterimages(afterimages)
            .WithFocus(focus)
            .WithStage(stage)
            .WithCharge(charge)
            .Build();
        scene.GetComponents<AssetPreloader>().FirstOrDefault()?.RegisterPreparation(presentation);
        try {

            IReadOnlyList<IJustDodgeReaction> reactions = new JustDodgeReactionsBuilder()
                .WithReaction(new FairyJustDodgeReaction(profile.Fairy.JustDodge, dispatcher))
                .WithReaction(new SkillBonusJustDodgeReaction(skills, elements))
                .WithReaction(new ScreenJustDodgeReaction(screens, profile.JustDodge, actor.GameObject))
                .WithReaction(new WorldTimeJustDodgeReaction(world, profile.JustDodge.WitchTime))
                .WithReaction(new AfterimageJustDodgeReaction(afterimages))
                .WithReaction(new FocusJustDodgeReaction(focus))
                .WithReaction(new StageJustDodgeReaction(stage, motion, profile.JustDodge.WitchTime))
                .Build();
            PlayerJustDodgeHandler justDodge = new PlayerJustDodgeHandler.Builder()
                .WithActivity(activity)
                .WithReactions(reactions)
                .Build();
            PlayerStatusPresenter status = new PlayerStatusPresenter.Builder()
                .WithOwner(actor)
                .WithSkill(() => skills.Current(elements.Current.Id))
                .WithTargeting(targeting)
                .WithStamina(stamina)
                .WithElements(elements)
                .WithSkills(skills)
                .Build();
            return new PlayerRuntime(new PlayerRuntimeParts { Actor = actor, Profile = profile, Context = context,
                MovementReference = movementReference, Camera = camera, Animator = animator, Grounding = grounding,
                Input = input, Elements = elements, Stamina = stamina, Skills = skills, LockOn = lockOn, Combo = combo,
                Airborne = airborne, Timeline = timeline, Machine = machine, Actions = actions,
                ActionContext = actionContext, States = states, Dead = dead, JustDodgeTimeline = justDodgeTimeline,
                HitTimeline = hit, JustDodge = justDodge, Presentation = presentation, Status = status, Platform = platform, });

        }
        catch {

            presentation.Dispose();
            throw;

        }

    }

    /// <summary>
    /// PlayerのDamageと表情参照を検証したTimelineを読み込む。
    /// </summary>
    /// <param name="profile">Profile設定</param>
    /// <param name="assets">Asset取得口</param>
    /// <param name="path">TimelineのPath</param>
    /// <returns>検証済みTimeline</returns>
    private static ActionTimeline LoadTimeline(PlayerProfile profile, AssetManager assets, string path) {

        ActionTimeline timeline = ActionTimeline.Load(assets, path);
        profile.Damage.ValidateTimeline(timeline, path);
        profile.Face.ValidateEvents(timeline.Events.Concat(timeline.HitEvents), path);
        return timeline;

    }

}
