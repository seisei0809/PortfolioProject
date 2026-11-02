#pragma once

#include <Core/CoreAPI.h>

#include "GameTypes.h"

struct CoreBuildSettings;
class PreparedAssetCache;
class PhysicsSystem;
class ParticleEffectManager;
class WindowSystem;
class EffekseerSystem;

/// <summary>
/// RenderingAudioDebugDataで受け渡すDataをまとめる構造体。
/// </summary>
struct RenderingAudioDebugData {

	// Output Device Namesを保持する。
	const std::vector<std::string> *outputDeviceNames = nullptr;
	// Default Output Device Nameを保持する。
	const std::string *defaultOutputDeviceName = nullptr;
	// Current Output Device Nameを保持する。
	const std::string *currentOutputDeviceName = nullptr;
	// Selected Output Device Indexを保持する。
	int selectedOutputDeviceIndex = 0;

};

// DirectX12描画と、描画に直結するModel/Material/UI/Light Resourceだけを扱う。
// Audio / Physics / ParticleのLifecycleとRuntime Handleは所有しない。
/// <summary>
/// RenderingSystem Subsystemの初期化、更新、Resource解放を担当する。
/// </summary>
class RenderingSystem final {
public:
	/// <summary>
	/// Rendering Systemを初期化する。
	/// </summary>
	RenderingSystem();
	/// <summary>
	/// Rendering Systemを破棄する。
	/// </summary>
	~RenderingSystem();
	/// <summary>
	/// Rendering SystemのCopyを禁止する。
	/// </summary>
	RenderingSystem(const RenderingSystem &) = delete;
	/// <summary>
	/// Rendering SystemのCopy代入を禁止する。
	/// </summary>
	/// <returns>この関数はdeleteされており呼び出せない。</returns>
	RenderingSystem &operator=(const RenderingSystem &) = delete;
	/// <summary>
	/// 使用するResourceと初期状態を構築する。
	/// </summary>
	/// <param name="window">描画対象WindowとMessageを処理する管理元</param>
	/// <param name="settings">Initializeへ適用する設定Data</param>
	/// <param name="preparedAssets">Workerで準備済みCPU Asset Cache</param>
	/// <param name="physicsSystem">Bone Sway連携に参照するPhysicsSystem</param>
	/// <param name="particleEffects">描画対象Particle一覧</param>
	/// <param name="audioInitializationTimeMilliseconds">Audio Subsystem初期化に要した時間（ms）</param>
	void Initialize(WindowSystem &window, const CoreBuildSettings &settings, PreparedAssetCache &preparedAssets,
	                PhysicsSystem &physicsSystem, const ParticleEffectManager &particleEffects,
	                float audioInitializationTimeMilliseconds);
	/// <summary>
	/// 所有するResourceを終了処理して解放する。
	/// </summary>
	void Shutdown();
	/// <summary>
	/// Effekseer Systemを参照する。所有権はRenderingSystemに残る。
	/// </summary>
	/// <returns>Effekseer Systemへの参照</returns>
	EffekseerSystem &Effekseer();
	/// <summary>
	/// Animationsを更新する。
	/// </summary>
	/// <param name="deltaSeconds">前Frameからの経過秒数</param>
	void UpdateAnimations(double deltaSeconds);
	/// <summary>
	/// Physics Frameを事前準備する。
	/// </summary>
	void PreparePhysicsFrame();
	/// <summary>
	/// Physics Frameを適用する。
	/// </summary>
	void ApplyPhysicsFrame();
	/// <summary>
	/// Debug Uiを更新する。
	/// </summary>
	/// <param name="deltaSeconds">前Frameからの経過秒数</param>
	/// <param name="fps">計測したFrames Per Second</param>
	/// <param name="toggleVisibility">Debug UI表示切替要求</param>
	/// <param name="audioDebugData">audioDebugへ適用するData</param>
	/// <returns>現在状態が条件を満たす場合はtrueを返す。</returns>
	int UpdateDebugUi(double deltaSeconds, double fps, bool toggleVisibility,
	                  const RenderingAudioDebugData &audioDebugData);
	/// <summary>
	/// Debug UIが表示中か返す。
	/// </summary>
	/// <returns>表示中ならtrue</returns>
	bool IsDebugUiVisible() const;
	/// <summary>
	/// Frameを開始する。
	/// </summary>
	void BeginFrame();
	/// <summary>
	/// Frameを終了する。
	/// </summary>
	void EndFrame();
	/// <summary>
	/// 対象のSizeを変更する。
	/// </summary>
	/// <param name="width">対象の横幅</param>
	/// <param name="height">対象の縦幅</param>
	void Resize(std::uint32_t width, std::uint32_t height);
	/// <summary>
	/// Fullscreenを設定する。
	/// </summary>
	/// <param name="fullscreenEnabled">Exclusive Fullscreenを要求する場合はtrue</param>
	/// <returns>条件を満たす場合はtrueを返す。</returns>
	bool SetFullscreen(bool fullscreenEnabled);
	/// <summary>
	/// Exclusive Fullscreenかどうかを確認する。
	/// </summary>
	/// <returns>条件を満たす場合はtrueを返す。</returns>
	bool IsExclusiveFullscreen() const;
	/// <summary>
	/// Cameraを設定する。
	/// </summary>
	/// <param name="camera">描画とAudio Listenerへ反映するCamera Data</param>
	void SetCamera(const CoreCameraData &camera);
	/// <summary>
	/// Skyboxと距離Fogの設定を描画担当へ渡す。
	/// </summary>
	/// <param name="environment">描画する環境設定</param>
	void SetEnvironment(const CoreEnvironmentData &environment);
	/// <summary>
	/// 検証・Handle解決済みのデカール一覧を描画担当へ渡す。
	/// </summary>
	/// <param name="decals">描画順の投影箱</param>
	void SetDecals(const std::vector<DecalDrawData> &decals);
	/// <summary>
	/// Render Settingsを設定する。
	/// </summary>
	/// <param name="settings">SetRenderSettingsへ適用する設定Data</param>
	void SetRenderSettings(const CoreRenderSettingsData &settings);
	/// <summary>
	/// Modelを生成する。
	/// </summary>
	/// <param name="createData">createへ適用するData</param>
	/// <param name="transform">対象Objectへ適用するTransform</param>
	/// <returns>生成したModelを返す。</returns>
	std::uint64_t CreateModel(const CoreModelCreateData &createData, const Transform &transform);
	/// <summary>
	/// Modelを破棄する。
	/// </summary>
	/// <param name="modelId">対象ModelのRuntime ID</param>
	void DestroyModel(std::uint64_t modelId);
	/// <summary>
	/// Model Transformを設定する。
	/// </summary>
	/// <param name="modelId">対象ModelのRuntime ID</param>
	/// <param name="transform">対象Objectへ適用するTransform</param>
	void SetModelTransform(std::uint64_t modelId, const Transform &transform);
	/// <summary>
	/// Model Materialを設定する。
	/// </summary>
	/// <param name="modelId">対象ModelのRuntime ID</param>
	/// <param name="materialSlot">0始まりのModel Material Slot</param>
	/// <param name="materialId">対象MaterialのRuntime ID</param>
	void SetModelMaterial(std::uint64_t modelId, std::uint32_t materialSlot, std::uint64_t materialId);
	/// <summary>
	/// Model Materialを初期状態へ戻す。
	/// </summary>
	/// <param name="modelId">対象ModelのRuntime ID</param>
	/// <param name="materialSlot">0始まりのModel Material Slot</param>
	void ResetModelMaterial(std::uint64_t modelId, std::uint32_t materialSlot);
	/// <summary>
	/// Model Enabledを設定する。
	/// </summary>
	/// <param name="modelId">対象ModelのRuntime ID</param>
	/// <param name="enabled">有効にする場合はtrue</param>
	void SetModelEnabled(std::uint64_t modelId, bool enabled);
	/// <summary>
	/// Model Animationを設定する。
	/// </summary>
	/// <param name="modelId">対象ModelのRuntime ID</param>
	/// <param name="clipName">再生するAnimation Clip名</param>
	/// <param name="restart">先頭から再開する場合はtrue</param>
	void SetModelAnimation(std::uint64_t modelId, std::string_view clipName, bool restart);
	/// <summary>
	/// Model Animation Playbackを設定する。
	/// </summary>
	/// <param name="modelId">対象ModelのRuntime ID</param>
	/// <param name="loop">Loop再生する場合はtrue</param>
	/// <param name="speed">再生または移動に使用するSpeed</param>
	void SetModelAnimationPlayback(std::uint64_t modelId, bool loop, float speed);
	/// <summary>
	/// 現在Clipの指定秒へ移り、切替中の補間と揺れ物を再同期する。
	/// </summary>
	/// <param name="modelId">対象ModelのRuntime ID</param>
	/// <param name="seconds">0以上の有限秒。準備済みClipの終端を超える値は終端へ収める</param>
	void SetModelAnimationTime(std::uint64_t modelId, float seconds);
	/// <summary>
	/// 再生中Clipの現在秒と全長を取得する。
	/// </summary>
	/// <param name="modelId">対象ModelのRuntime ID</param>
	/// <returns>現在秒と全長秒の組。繰返し時の現在秒はClip内へ戻る</returns>
	std::pair<double, double> GetModelAnimationClock(std::uint64_t modelId) const;
	/// <summary>
	/// Model Animation Finishedかどうかを確認する。
	/// </summary>
	/// <param name="modelId">対象ModelのRuntime ID</param>
	/// <returns>条件を満たす場合はtrueを返す。</returns>
	bool IsModelAnimationFinished(std::uint64_t modelId) const;
	/// <summary>
	/// 現在のAnimation時刻でのSkeleton NodeのModel空間位置を取得する。
	/// </summary>
	/// <param name="modelId">対象ModelのRuntime ID</param>
	/// <param name="nodeName">Skeleton Node名</param>
	/// <param name="outPosition">見つかった場合のModel空間位置</param>
	/// <returns>Model Instanceが生成済みでNodeが見つかった場合はtrueを返す。</returns>
	bool TryGetModelNodePosition(std::uint64_t modelId, std::string_view nodeName,
	                             DirectX::XMFLOAT3 &outPosition) const;
	/// <summary>
	/// Skeleton NodeのLocal回転へ、Animationの上から重ねる回転Offsetを設定する。
	/// </summary>
	/// <param name="modelId">対象ModelのRuntime ID</param>
	/// <param name="nodeName">Skeleton Node名</param>
	/// <param name="rotation">重ねる回転（Quaternion）</param>
	/// <returns>Model Instanceが生成済みでNodeが見つかった場合はtrueを返す。</returns>
	bool SetModelNodeRotationOffset(std::uint64_t modelId, std::string_view nodeName,
	                                const DirectX::XMFLOAT4 &rotation);
	/// <summary>
	/// Animationの上から重ねた回転Offsetをすべて外す。
	/// </summary>
	/// <param name="modelId">対象ModelのRuntime ID</param>
	void ClearModelNodeRotationOffsets(std::uint64_t modelId);
	/// <summary>
	/// 次のClip切り替えから使うCrossfadeの秒数を設定する。0ならカットで切り替える。
	/// </summary>
	/// <param name="modelId">対象ModelのRuntime ID</param>
	/// <param name="seconds">補間にかける秒数</param>
	void SetModelAnimationCrossfade(std::uint64_t modelId, float seconds);
	/// <summary>
	/// 同一Modelの表示Poseを複写し、AnimationとSwayを固定する。
	/// </summary>
	/// <param name="destinationId">固定表示先のRuntime ID</param>
	/// <param name="sourceId">表示Poseの取得元Runtime ID</param>
	void CopyModelPoseFrom(std::uint64_t destinationId, std::uint64_t sourceId);
	/// <summary>
	/// 共有Materialを変更せずInstanceだけの色・Alpha・合成を設定する。
	/// </summary>
	/// <param name="modelId">対象ModelのRuntime ID</param>
	/// <param name="tint">RGB倍率とAlpha倍率</param>
	/// <param name="blendMode">Instance固有の合成方法</param>
	void SetModelTintOverride(std::uint64_t modelId, const DirectX::XMFLOAT4 &tint, CoreBlendMode blendMode);
	/// <summary>
	/// 非Instanced Modelの描画層を設定する。
	/// </summary>
	/// <param name="modelId">対象Model ID</param>
	/// <param name="renderLayer">Sceneまたは画面効果後</param>
	void SetModelRenderLayer(std::uint64_t modelId, CoreRenderLayer renderLayer);
	/// <summary>
	/// 対象Modelの不透明面へ投影を重ねるかを設定する。
	/// </summary>
	/// <param name="modelId">対象Model ID</param>
	/// <param name="receivesDecals">投影を受けるか</param>
	void SetModelReceivesDecals(std::uint64_t modelId, bool receivesDecals);
	/// <summary>
	/// 非Instanced Modelの全SlotのMaterialを上書きする。
	/// </summary>
	/// <param name="modelId">対象Model ID</param>
	/// <param name="materialId">共有Material ID。0で解除</param>
	void SetModelMaterialForAllSlots(std::uint64_t modelId, std::uint64_t materialId);
	/// <summary>
	/// 指定した元SlotをこのModel Instanceだけ非表示にする。
	/// </summary>
	/// <param name="modelId">対象Model ID</param>
	/// <param name="slots">非表示にする元Slot名</param>
	void SetModelHiddenSourceSlots(std::uint64_t modelId, const std::vector<std::string> &slots);
	/// <summary>
	/// 独立したMorph Weightを置き換える。
	/// </summary>
	/// <param name="modelId">対象Model ID</param>
	/// <param name="requests">名前とWeight</param>
	void SetModelMorphWeights(std::uint64_t modelId, const std::vector<std::pair<std::string, float>> &requests);
	/// <summary>
	/// 読み込み済みModelのMorph名を取得する。
	/// </summary>
	/// <param name="modelId">対象Model ID</param>
	/// <returns>改行区切りのUTF-8名</returns>
	std::string GetModelMorphNames(std::uint64_t modelId);
	/// <summary>
	/// Model Morphを設定する。
	/// </summary>
	/// <param name="modelId">対象ModelのRuntime ID</param>
	/// <param name="targetName">AnimationまたはMorphの対象名</param>
	/// <param name="weight">Morph Targetへ適用するWeight</param>
	void SetModelMorph(std::uint64_t modelId, std::string_view targetName, float weight);
	/// <summary>
	/// Model Morphsをクリアする。
	/// </summary>
	/// <param name="modelId">対象ModelのRuntime ID</param>
	void ClearModelMorphs(std::uint64_t modelId);
	/// <summary>
	/// Materialを生成する。
	/// </summary>
	/// <returns>生成したMaterialを返す。</returns>
	std::uint64_t CreateMaterial();
	/// <summary>
	/// Materialを破棄する。
	/// </summary>
	/// <param name="materialId">対象MaterialのRuntime ID</param>
	void DestroyMaterial(std::uint64_t materialId);
	/// <summary>
	/// Material Builtin Shaderを設定する。
	/// </summary>
	/// <param name="materialId">対象MaterialのRuntime ID</param>
	/// <param name="shaderName">BuiltinまたはCustom Shader名</param>
	void SetMaterialBuiltinShader(std::uint64_t materialId, std::string_view shaderName);
	/// <summary>
	/// Material Custom Shaderを設定する。
	/// </summary>
	/// <param name="materialId">対象MaterialのRuntime ID</param>
	/// <param name="shaderAssetPath">shaderAssetのLogical PathまたはFile Path</param>
	void SetMaterialCustomShader(std::uint64_t materialId, std::string_view shaderAssetPath);
	/// <summary>
	/// Material Floatを設定する。
	/// </summary>
	/// <param name="materialId">対象MaterialのRuntime ID</param>
	/// <param name="parameterName">Material Parameter名</param>
	/// <param name="value">Material float Parameterへ設定する値</param>
	void SetMaterialFloat(std::uint64_t materialId, std::string_view parameterName, float value);
	/// <summary>
	/// Material Vector4を設定する。
	/// </summary>
	/// <param name="materialId">対象MaterialのRuntime ID</param>
	/// <param name="parameterName">Material Parameter名</param>
	/// <param name="value">SetMaterialVector4へ適用する値</param>
	void SetMaterialVector4(std::uint64_t materialId, std::string_view parameterName,
	                        const std::array<float, 4> &value);
	/// <summary>
	/// Material Textureを設定する。
	/// </summary>
	/// <param name="materialId">対象MaterialのRuntime ID</param>
	/// <param name="textureName">MaterialまたはModelが参照するTexture名</param>
	/// <param name="texturePath">Texture AssetのPath</param>
	void SetMaterialTexture(std::uint64_t materialId, std::string_view textureName,
	                        const std::filesystem::path &texturePath);
	/// <summary>
	/// Material Visibleを設定する。
	/// </summary>
	/// <param name="materialId">対象MaterialのRuntime ID</param>
	/// <param name="visible">描画対象にする場合はtrue</param>
	void SetMaterialVisible(std::uint64_t materialId, bool visible);
	/// <summary>
	/// Material Blend Modeを設定する。
	/// </summary>
	/// <param name="materialId">対象MaterialのRuntime ID</param>
	/// <param name="blendMode">適用するOpaque / Transparent / Additive Blend Mode</param>
	void SetMaterialBlendMode(std::uint64_t materialId, CoreBlendMode blendMode);
	/// <summary>
	/// Slotの元TextureとDiffuse色を演出Materialへ引き継ぐかを設定する。
	/// </summary>
	/// <param name="materialId">対象MaterialのRuntime ID</param>
	/// <param name="enabled">継承する場合はtrue</param>
	void SetMaterialSurfaceInheritance(std::uint64_t materialId, bool enabled);
	/// <summary>
	/// 元の合成方法とSlot名で演出の描画対象を制限する。
	/// </summary>
	/// <param name="materialId">対象MaterialのID</param>
	/// <param name="opaqueOnly">元SlotがOpaqueの時だけ表示するか</param>
	/// <param name="excludedSlots">除外する元Slot名</param>
	void SetMaterialSurfaceSelection(std::uint64_t materialId, bool opaqueOnly,
	                                 const std::vector<std::string> &excludedSlots);
	/// <summary>
	/// 描画用途に対応するPSOを再生前にCacheへ用意する。
	/// </summary>
	/// <param name="materialId">対象MaterialのRuntime ID</param>
	/// <param name="useSkinning">SkinningのModel描画</param>
	/// <param name="usage">Model・Fullscreen・Decalの準備用途</param>
	void PrepareMaterial(std::uint64_t materialId, bool useSkinning, CoreMaterialUsage usage);
	/// <summary>
	/// Post Processをクリアする。
	/// </summary>
	void ClearPostProcess();
	/// <summary>
	/// Post Processを追加する。
	/// </summary>
	/// <param name="materialId">対象MaterialのRuntime ID</param>
	void AddPostProcess(std::uint64_t materialId);
	/// <summary>
	/// Spriteを生成する。
	/// </summary>
	/// <param name="texturePath">Texture AssetのPath</param>
	/// <param name="spriteData">Spriteへ適用する描画Data</param>
	/// <returns>生成したSpriteを返す。</returns>
	std::uint64_t CreateSprite(const std::filesystem::path &texturePath, const CoreSpriteData &spriteData);
	/// <summary>
	/// Sprite Dataを設定する。
	/// </summary>
	/// <param name="spriteId">対象SpriteのRuntime ID</param>
	/// <param name="spriteData">Spriteへ適用する描画Data</param>
	void SetSpriteData(std::uint64_t spriteId, const CoreSpriteData &spriteData);
	/// <summary>
	/// Spriteを破棄する。
	/// </summary>
	/// <param name="spriteId">対象SpriteのRuntime ID</param>
	void DestroySprite(std::uint64_t spriteId);
	/// <summary>
	/// Font Resourceを生成する。
	/// </summary>
	/// <param name="fontData">Font生成に使用する設定Data</param>
	/// <returns>生成したFont Resourceを返す。</returns>
	std::uint64_t CreateFontResource(const CoreFontCreateData &fontData);
	/// <summary>
	/// Fontを破棄する。
	/// </summary>
	/// <param name="fontId">対象FontのRuntime ID</param>
	void DestroyFont(std::uint64_t fontId);
	/// <summary>
	/// Textを生成する。
	/// </summary>
	/// <param name="fontId">対象FontのRuntime ID</param>
	/// <param name="text">設定または変換する文字列</param>
	/// <param name="textData">Textへ適用する描画Data</param>
	/// <returns>生成したTextを返す。</returns>
	std::uint64_t CreateText(std::uint64_t fontId, std::string_view text, const CoreTextData &textData);
	/// <summary>
	/// Text Contentを設定する。
	/// </summary>
	/// <param name="textId">対象TextのRuntime ID</param>
	/// <param name="text">設定または変換する文字列</param>
	void SetTextContent(std::uint64_t textId, std::string_view text);
	/// <summary>
	/// Text Dataを設定する。
	/// </summary>
	/// <param name="textId">対象TextのRuntime ID</param>
	/// <param name="textData">Textへ適用する描画Data</param>
	void SetTextData(std::uint64_t textId, const CoreTextData &textData);
	/// <summary>
	/// Textを破棄する。
	/// </summary>
	/// <param name="textId">対象TextのRuntime ID</param>
	void DestroyText(std::uint64_t textId);
	/// <summary>
	/// Lightを生成する。
	/// </summary>
	/// <param name="lightData">Lightへ適用する描画Data</param>
	/// <returns>生成したLightを返す。</returns>
	std::uint64_t CreateLight(const CoreLightData &lightData);
	/// <summary>
	/// Light Dataを設定する。
	/// </summary>
	/// <param name="lightId">対象LightのRuntime ID</param>
	/// <param name="lightData">Lightへ適用する描画Data</param>
	void SetLightData(std::uint64_t lightId, const CoreLightData &lightData);
	/// <summary>
	/// Light Enabledを設定する。
	/// </summary>
	/// <param name="lightId">対象LightのRuntime ID</param>
	/// <param name="enabled">有効にする場合はtrue</param>
	void SetLightEnabled(std::uint64_t lightId, bool enabled);
	/// <summary>
	/// Lightを破棄する。
	/// </summary>
	/// <param name="lightId">対象LightのRuntime ID</param>
	void DestroyLight(std::uint64_t lightId);
	/// <summary>
	/// 垂直同期を実行中に切り替える。
	/// </summary>
	/// <param name="enabled">有効ならtrue</param>
	void SetVSync(bool enabled);
	/// <summary>
	/// 垂直同期の現在の設定を返す。
	/// </summary>
	/// <returns>有効ならtrue</returns>
	bool GetVSync() const;

private:
	struct Implementation;

	// Implementationを保持する。
	std::unique_ptr<Implementation> m_implementation;

};
