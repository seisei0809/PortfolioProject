using System.Runtime.InteropServices;
using System.Numerics;
using Seisei3DActionGame.Framework;
using Seisei3DActionGame.Rendering;
using Seisei3DActionGame.Physics;

namespace Seisei3DActionGame.Native;

public unsafe sealed partial class CoreRuntime {

    /// <summary>
    /// Model Assetを事前準備する。Worker Threadから呼び、解析だけを行う。GPUのResourceはComponentがMain Threadで作る。
    /// </summary>
    /// <param name="configAssetPath">configAssetのLogical PathまたはFile Path</param>
    /// <param name="useSkinning">Skinning機能を有効にする場合はtrue</param>
    /// <param name="useMorphTargets">MorphTargets機能を有効にする場合はtrue</param>
    internal void PrepareModelAsset(string configAssetPath, bool useSkinning, bool useMorphTargets) {

        using NativeUtf8String nativePath = new(configAssetPath);
        CoreException.ThrowIfFailed(NativeMethods.Core_AssetPrepareModel(Handle, nativePath.Pointer,
            useSkinning ? 1 : 0, useMorphTargets ? 1 : 0));

    }
    /// <summary>
    /// Texture Assetを事前準備する。
    /// </summary>
    /// <param name="textureAssetPath">textureAssetのLogical PathまたはFile Path</param>
    internal void PrepareTextureAsset(string textureAssetPath) {

        using NativeUtf8String nativePath = new(textureAssetPath);
        CoreException.ThrowIfFailed(NativeMethods.Core_AssetPrepareTexture(Handle, nativePath.Pointer));

    }
    /// <summary>
    /// Audio Assetを事前準備する。
    /// </summary>
    /// <param name="audioAssetPath">audioAssetのLogical PathまたはFile Path</param>
    /// <param name="spatial">3D距離減衰を有効にする場合はtrue</param>
    internal void PrepareAudioAsset(string audioAssetPath, bool spatial) {

        using NativeUtf8String nativePath = new(audioAssetPath);
        CoreException.ThrowIfFailed(NativeMethods.Core_AssetPrepareAudio(Handle, nativePath.Pointer, spatial ? 1 : 0));

    }
    /// <summary>
    /// FontのRasterize結果を準備し、Main Threadで確定できる状態にする。
    /// </summary>
    /// <param name="fontAssetPath">Pack内のFont FileのPath</param>
    /// <param name="registeredCharacters">Font Atlasへ登録する文字の一覧</param>
    /// <param name="sourcePixelHeight">Fontを焼き込む基準のPixel高さ</param>
    /// <param name="atlasWidth">文字Atlasの横Pixel数</param>
    /// <param name="atlasHeight">文字Atlasの縦Pixel数</param>
    /// <param name="glyphPadding">Glyphの間に置くPixel余白</param>
    internal void PrepareFontAsset(string fontAssetPath, string registeredCharacters, float sourcePixelHeight,
        uint atlasWidth, uint atlasHeight, uint glyphPadding) {

        using NativeUtf8String nativeFontPath = new(fontAssetPath);
        using NativeUtf8String nativeCharacters = new(registeredCharacters);
        CoreFontCreateData fontData = new() {

            fontAssetPathUtf8 = nativeFontPath.Pointer,
            registeredCharactersUtf8 = nativeCharacters.Pointer,
            sourcePixelHeight = sourcePixelHeight,
            atlasWidth = atlasWidth,
            atlasHeight = atlasHeight,
            glyphPadding = glyphPadding

        };
        CoreException.ThrowIfFailed(NativeMethods.Core_AssetPrepareFont(Handle, &fontData));

    }
    /// <summary>
    /// 読み込み済みMeshから描画用Modelを生成する。
    /// </summary>
    /// <param name="request">呼び出し時に固定した実行情報</param>
    /// <returns>CreateModelの処理結果</returns>
    internal NativeModel CreateModel(ModelCreation request) {

        string configAssetPath = request.ConfigAssetPath;
        string instanceName = request.InstanceName;
        Transform transform = request.Transform;
        string? initialAnimation = request.InitialAnimation;
        bool useInstancing = request.UseInstancing;
        bool useSkinning = request.UseSkinning;
        bool useMorphTargets = request.UseMorphTargets;
        bool useSway = request.UseSway;
        // 生成に必要な設定を確定し、Runtime Resourceを組み立てる。
        using NativeUtf8String nativeConfigPath = new(configAssetPath);
        using NativeUtf8String nativeInstanceName = new(instanceName);
        using NativeUtf8String nativeInitialAnimation = new(initialAnimation);
        CoreModelCreateData createData = new() {

            configAssetPathUtf8 = nativeConfigPath.Pointer,
            instanceNameUtf8 = nativeInstanceName.Pointer,
            transform = NativeModel.ToCoreTransformData(transform),
            initialAnimationUtf8 = nativeInitialAnimation.Pointer,
            useInstancing = useInstancing ? 1 : 0,
            useSkinning = useSkinning ? 1 : 0,
            useMorphTargets = useMorphTargets ? 1 : 0,
            useSway = useSway ? 1 : 0,
            sourceUnitScale = request.SourceUnitScale

        };
        void* modelHandle = null;
        CoreException.ThrowIfFailed(NativeMethods.Model_Create(Handle, &createData, &modelHandle));
        return new NativeModel(modelHandle);

    }
    /// <summary>
    /// Materialを生成する。
    /// </summary>
    internal NativeMaterial CreateMaterial() {

        // 生成に必要な設定を確定し、Runtime Resourceを組み立てる。
        void* materialHandle = null;
        CoreException.ThrowIfFailed(NativeMethods.Material_Create(Handle, &materialHandle));
        return new NativeMaterial(materialHandle);

    }
    /// <summary>
    /// Spriteを生成する。
    /// </summary>
    /// <param name="textureAssetPath">textureAssetのLogical PathまたはFile Path</param>
    /// <param name="spriteData">Spriteへ適用する描画Data</param>
    internal NativeSprite CreateSprite(string textureAssetPath, CoreSpriteData spriteData) {

        // 生成に必要な設定を確定し、Runtime Resourceを組み立てる。
        using NativeUtf8String nativeTexturePath = new(textureAssetPath);
        void* spriteHandle = null;
        CoreException.ThrowIfFailed(NativeMethods.Sprite_Create(Handle, nativeTexturePath.Pointer, &spriteData, &spriteHandle));
        return new NativeSprite(spriteHandle);

    }
    /// <summary>
    /// FontとAtlasの設定からNative Fontを生成する。
    /// </summary>
    /// <param name="fontAssetPath">Pack内のFont FileのPath</param>
    /// <param name="registeredCharacters">Font Atlasへ登録する文字の一覧</param>
    /// <param name="sourcePixelHeight">Fontを焼き込む基準のPixel高さ</param>
    /// <param name="atlasWidth">文字Atlasの横Pixel数</param>
    /// <param name="atlasHeight">文字Atlasの縦Pixel数</param>
    /// <param name="glyphPadding">Glyphの間に置くPixel余白</param>
    /// <returns>CreateFontの処理結果</returns>
    internal NativeFont CreateFont(string fontAssetPath, string registeredCharacters, float sourcePixelHeight,
        uint atlasWidth, uint atlasHeight, uint glyphPadding) {

        // 生成に必要な設定を確定し、Runtime Resourceを組み立てる。
        using NativeUtf8String nativeFontPath = new(fontAssetPath);
        using NativeUtf8String nativeCharacters = new(registeredCharacters);
        CoreFontCreateData fontData = new() {

            fontAssetPathUtf8 = nativeFontPath.Pointer,
            registeredCharactersUtf8 = nativeCharacters.Pointer,
            sourcePixelHeight = sourcePixelHeight,
            atlasWidth = atlasWidth,
            atlasHeight = atlasHeight,
            glyphPadding = glyphPadding

        };
        void* fontHandle = null;
        CoreException.ThrowIfFailed(NativeMethods.Font_Create(Handle, &fontData, &fontHandle));
        return new NativeFont(fontHandle);

    }
    /// <summary>
    /// Textを生成する。
    /// </summary>
    /// <param name="font">Textが参照する共有Font Resource</param>
    /// <param name="text">設定または変換する文字列</param>
    /// <param name="textData">Textへ適用する描画Data</param>
    internal NativeText CreateText(NativeFont font, string text, CoreTextData textData) {

        // 生成に必要な設定を確定し、Runtime Resourceを組み立てる。
        ArgumentValidation.NotNull(font);
        ArgumentValidation.NotNull(text);
        using NativeUtf8String nativeText = new(text);
        void* textHandle = null;
        CoreException.ThrowIfFailed(NativeMethods.Text_Create(Handle, font.DangerousHandle, nativeText.Pointer, &textData, &textHandle));
        return new NativeText(textHandle);

    }
    /// <summary>
    /// Audio Sourceを生成する。
    /// </summary>
    /// <param name="audioAssetPath">audioAssetのLogical PathまたはFile Path</param>
    /// <param name="sourceData">Audio Sourceへ適用する再生Data</param>
    internal NativeAudioSource CreateAudioSource(string audioAssetPath, CoreAudioSourceData sourceData) {

        // 生成に必要な設定を確定し、Runtime Resourceを組み立てる。
        using NativeUtf8String nativeAudioPath = new(audioAssetPath);
        void* sourceHandle = null;
        CoreException.ThrowIfFailed(NativeMethods.AudioSource_Create(Handle, nativeAudioPath.Pointer, &sourceData, &sourceHandle));
        return new NativeAudioSource(sourceHandle);

    }
    /// <summary>
    /// Lightを生成する。
    /// </summary>
    /// <param name="data">光源の種類・位置・色</param>
    internal NativeLight CreateLight(CoreLightData data) {

        // 生成に必要な設定を確定し、Runtime Resourceを組み立てる。
        void* lightHandle = null;
        CoreException.ThrowIfFailed(NativeMethods.Light_Create(Handle, &data, &lightHandle));
        return new NativeLight(lightHandle);

    }
    /// <summary>
    /// Physics Bodyを生成する。
    /// </summary>
    /// <param name="transform">対象Objectへ適用するTransform</param>
    /// <param name="data">物体の種類・形・質量などの設定</param>
    /// <returns>作った物体</returns>
    internal NativePhysicsBody CreatePhysicsBody(Transform transform, CorePhysicsBodyData data) {

        // 生成に必要な設定を確定し、Runtime Resourceを組み立てる。
        CoreTransformData nativeTransform = NativeModel.ToCoreTransformData(transform);
        void* bodyHandle = null;
        CoreException.ThrowIfFailed(NativeMethods.PhysicsBody_Create(Handle, &nativeTransform, &data, &bodyHandle));
        return new NativePhysicsBody(bodyHandle);

    }
    /// <summary>
    /// 指定したRayと衝突MaskでNative Physicsへ問い合わせる。
    /// </summary>
    /// <param name="request">呼び出し時に固定した実行情報</param>
    /// <returns>RaycastPhysicsの処理結果</returns>
    internal (bool Hit, Vector3 Position, Vector3 Normal, float Distance, uint CollisionId, ulong UserId) RaycastPhysics(PhysicsRay request) {

        Vector3 origin = request.Origin;
        Vector3 direction = request.Direction;
        float distance = request.Distance;
        uint collisionLayer = request.CollisionLayer;
        uint collisionMask = request.CollisionMask;
        uint collisionId = request.CollisionId;
        uint ignoredCollisionIds = request.IgnoredCollisionIds;
        bool hitTriggers = request.HitTriggers;
        bool hitStatic = request.HitStatic;
        bool hitDynamic = request.HitDynamic;
        CorePhysicsRaycastData data = default;
        data.origin[0] = origin.X;
        data.origin[1] = origin.Y;
        data.origin[2] = origin.Z;
        data.direction[0] = direction.X;
        data.direction[1] = direction.Y;
        data.direction[2] = direction.Z;
        data.distance = distance;
        data.collisionLayer = collisionLayer;
        data.collisionMask = collisionMask;
        data.collisionId = collisionId;
        data.ignoredCollisionIds = ignoredCollisionIds;
        data.hitTriggers = hitTriggers ? 1 : 0;
        data.hitStatic = hitStatic ? 1 : 0;
        data.hitDynamic = hitDynamic ? 1 : 0;
        CorePhysicsRaycastHit hit = default;
        CoreException.ThrowIfFailed(NativeMethods.Core_PhysicsRaycast(Handle, &data, &hit));
        return (hit.hit != 0, new Vector3(hit.position[0], hit.position[1], hit.position[2]), new Vector3(hit.normal[0],
            hit.normal[1], hit.normal[2]), hit.distance, hit.collisionId, hit.userId);

    }
    /// <summary>
    /// カプセルと重なる接触面ごとの解消方向を、呼出側が再利用する配列へ書き込む。
    /// </summary>
    /// <param name="query">カプセルと衝突条件</param>
    /// <param name="hits">結果の書き込み先</param>
    /// <returns>必要な要素数。容量より大きければ配列を拡張して再問い合わせする</returns>
    public int GetCapsulePenetrations(PhysicsCapsuleQuery query, Span<PhysicsPenetration> hits) {

        CorePhysicsCapsuleQuery data = default;
        data.point0[0] = query.Point0.X;
        data.point0[1] = query.Point0.Y;
        data.point0[2] = query.Point0.Z;
        data.point1[0] = query.Point1.X;
        data.point1[1] = query.Point1.Y;
        data.point1[2] = query.Point1.Z;
        data.radius = query.Radius;
        data.collisionLayer = query.Filter.CollisionLayer;
        data.collisionMask = query.Filter.CollisionMask;
        data.collisionId = query.Filter.CollisionId;
        data.ignoredCollisionIds = query.Filter.IgnoredCollisionIds;
        data.hitTriggers = query.Filter.HitTriggers ? 1 : 0;
        data.hitStatic = query.Filter.HitStatic ? 1 : 0;
        data.hitDynamic = query.Filter.HitDynamic ? 1 : 0;
        uint count = 0;
        Span<CorePhysicsPenetration> nativeHits = MemoryMarshal.Cast<PhysicsPenetration, CorePhysicsPenetration>(hits);
        CorePhysicsPenetration empty = new() { direction = default, depth = 0.0f, position = default, collisionId = 0, minimumTranslation = 0, userId = 0 };
        nativeHits.Fill(empty);
        fixed (CorePhysicsPenetration* buffer = nativeHits) {

            CoreException.ThrowIfFailed(NativeMethods.Core_PhysicsCapsulePenetrations(Handle, &data,
                buffer, checked((uint)hits.Length), &count));

        }
        return checked((int)count);

    }
    /// <summary>
    /// Particle Effectを再生する。
    /// </summary>
    /// <param name="effectAssetPath">Particle Effect JSONのLogical Asset Path</param>
    /// <param name="position">Effectを発生させるWorld座標</param>
    /// <returns>再生したEffectのNativeハンドルを所有する部品</returns>
    internal NativeParticleEffect PlayParticleEffect(string effectAssetPath, Vector3 position) {

        CoreParticleEffectData data = default;
        data.position[0] = position.X;
        data.position[1] = position.Y;
        data.position[2] = position.Z;
        using NativeUtf8String nativeEffectPath = new(effectAssetPath);
        void* effectHandle = null;
        CoreException.ThrowIfFailed(NativeMethods.ParticleEffect_Play(Handle, nativeEffectPath.Pointer, &data, &effectHandle));
        return new NativeParticleEffect(effectHandle);

    }
    /// <summary>
    /// Effekseer Effect Assetを読み込む。Pack内のFileだけを読み、Main Threadで呼ぶ。
    /// </summary>
    /// <param name="effectAssetPath">Effect FileのLogical Asset Path（.efkefcまたは.efk）</param>
    /// <param name="magnification">読込時にEffect全体へ掛ける拡大率</param>
    /// <returns>読み込んだEffect Assetを所有する部品</returns>
    internal NativeEffekseerEffect LoadEffekseerEffect(string effectAssetPath, float magnification) {

        using NativeUtf8String nativeEffectPath = new(effectAssetPath);
        void* effectHandle = null;
        CoreException.ThrowIfFailed(NativeMethods.EffekseerEffect_Load(Handle, nativeEffectPath.Pointer, magnification, &effectHandle));
        return new NativeEffekseerEffect(effectHandle);

    }
    /// <summary>
    /// Effekseerで再生中のInstanceをすべて停止する。
    /// </summary>
    internal void StopAllEffekseer() => CoreException.ThrowIfFailed(NativeMethods.Effekseer_StopAll(Handle));
    /// <summary>
    /// Effekseerで再生中のすべてのInstanceを一時停止または再開する（ヒットストップ用）。
    /// </summary>
    /// <param name="paused">一時停止する場合はtrue</param>
    internal void SetEffekseerPaused(bool paused) => CoreException.ThrowIfFailed(NativeMethods.Effekseer_SetAllPaused(Handle,
        paused ? 1 : 0));

}
