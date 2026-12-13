#pragma once

#include "DebugUi.h"
#include "ModelAnimation.h"
#include "ModelPhysics.h"
#include "TextResourceStore.h"
#include "GpuFence.h"
#include "GraphicsDevice.h"
#include "TextureSlots.h"
#include "DecalRenderer.h"
#include "DirectionalShadowProjection.h"
#include "CascadedShadowMap.h"
#include "EnvironmentRenderer.h"
#include "MaterialConstantArena.h"
#include "EffekseerSystem.h"
#include "FileLoader.h"
#include "ModelTypes.h"
#include "ImageLoader.h"
#include "InstanceVisibility.h"
#include "ModelLoader.h"
#include "ParticleEffectSystem.h"
#include "PhysicsSystem.h"
#include "PipelineStateManager.h"
#include "PreparedAssetCache.h"
#include "SceneLightManager.h"
#include "SpriteRenderer.h"
#include "CoreBuildSettings.h"
#include "CoreUtilities.h"
#include "WindowSystem.h"
#include "PhysicsDebugLineBuilder.h"
#include "ParticleVertexBuilder.h"
#include "RendererResources.h"
#include "RenderPassSequence.h"
#include "ResourceUploader.h"

/// <summary>
/// D3D12Rendererの描画状態と対応するNative Resourceを管理する。
/// </summary>
class D3D12Renderer {
public:
	/// <summary>
	/// Build設定とSubsystem参照をRenderer内部状態へ適用する。
	/// </summary>
	/// <param name="settings">起動設定（画面の大きさ・影の解像度・上限など）</param>
	void Configure(const CoreBuildSettings &settings);
	/// <summary>
	/// Dependenciesを接続する。
	/// </summary>
	/// <param name="preparedAssets">Workerで準備済みCPU Asset Cache</param>
	/// <param name="physicsSystem">Bone Sway連携に参照するPhysicsSystem</param>
	/// <param name="particleEffects">描画対象Particle一覧</param>
	void BindDependencies(PreparedAssetCache &preparedAssets, PhysicsSystem &physicsSystem,
	                      const ParticleEffectManager &particleEffects);
	/// <summary>
	/// 使用するResourceと初期状態を構築する。
	/// </summary>
	/// <param name="window">描画対象WindowとMessageを処理する管理元</param>
	/// <param name="audioInitializationTimeMilliseconds">Audio Subsystem初期化に要した時間（ms）</param>
	void Initialize(WindowSystem &window, float audioInitializationTimeMilliseconds);
	/// <summary>
	/// 全non-instanced ModelのAnimation再生時刻をdeltaSeconds分進める。
	/// </summary>
	/// <param name="deltaSeconds">前Frameからの経過秒数</param>
	void AdvanceAnimations(double deltaSeconds);
	/// <summary>
	/// Physics Frameを事前準備する。
	/// </summary>
	void PreparePhysicsFrame();
	/// <summary>
	/// 物理を進めた後、揺れ物の骨の姿勢を物理の結果へ合わせる。
	/// </summary>
	void ApplyPhysicsFrame();
	/// <summary>
	/// Debug表示を組み立て、表示で変えた設定を描画へ反映する。
	/// </summary>
	/// <param name="deltaSeconds">前Frameからの経過秒数</param>
	/// <param name="fps">計測したFrames Per Second</param>
	/// <param name="toggleVisibility">Debug UI表示切替要求</param>
	/// <param name="audioDebugData">パネルへ出す音声出力の一覧と選択中の番号</param>
	/// <returns>パネルで選ばれた音声出力の番号</returns>
	int UpdateDebugUi(double deltaSeconds, double fps, bool toggleVisibility,
	                  const RenderingAudioDebugData &audioDebugData);
	/// <summary>
	/// Debug UIが表示中か返す。
	/// </summary>
	/// <returns>表示中ならtrue</returns>
	bool IsDebugUiVisible() const;
	/// <summary>
	/// 現在の描画状態をCommandへ反映する。
	/// </summary>
	void Render();
	/// <summary>
	/// Gameから始める1Frameの描画を開始する。必要ならModelのGPU資源を先に作り直す。
	/// </summary>
	void BeginExternalFrame();
	/// <summary>
	/// 影・場面・Bloom・画面への順で描き、Frameを表示する。
	/// </summary>
	void EndExternalFrame();
	/// <summary>
	/// GPUの使用完了後にFullscreenを切り替え、次のPresentまでにBufferを更新する。
	/// </summary>
	/// <param name="fullscreenEnabled">Exclusive Fullscreenを要求する場合はtrue</param>
	/// <returns>指定状態へ切り替えられた場合はtrue</returns>
	bool SetFullscreen(bool fullscreenEnabled);
	/// <summary>
	/// Exclusive Fullscreenかどうかを確認する。
	/// </summary>
	/// <returns>条件を満たす場合はtrueを返す。</returns>
	bool IsExclusiveFullscreen() const;
	/// <summary>
	/// 今のFrameのCameraを設定する。
	/// </summary>
	/// <param name="camera">描画とAudio Listenerへ反映するCamera Data</param>
	void SetCamera(const CoreCameraData &camera);
	/// <summary>
	/// 背景の色・Bloom・影・描画の方式を変える。
	/// </summary>
	/// <param name="settings">Bloomなどの描画設定</param>
	void SetRenderSettings(const CoreRenderSettingsData &settings);
	/// <summary>
	/// 環境ShaderとSkybox Textureを準備し設定を適用する。
	/// </summary>
	/// <param name="environment">SkyboxとFogの設定</param>
	void SetEnvironment(const CoreEnvironmentData &environment);
	/// <summary>
	/// Materialと全投影箱の検証が成功した場合だけ一覧を更新する。
	/// </summary>
	/// <param name="decals">新しいデカールの一覧</param>
	void SetDecals(const std::vector<DecalDrawData> &decals);
	/// <summary>
	/// Modelの定義を登録し、実行時IDを返す。GPU資源は次のFrameの前にまとめて作る。
	/// </summary>
	/// <param name="createData">作るModelの設定</param>
	/// <param name="transform">Modelを置く位置・向き・大きさ</param>
	/// <returns>作ったModelのID</returns>
	std::uint64_t CreateModel(const CoreModelCreateData &createData, const Transform &transform);
	/// <summary>
	/// Modelを破棄する。
	/// </summary>
	/// <param name="modelId">対象ModelのRuntime ID</param>
	void DestroyModel(std::uint64_t modelId);
	/// <summary>
	/// Model Materialを初期状態へ戻す。
	/// </summary>
	/// <param name="modelId">対象ModelのRuntime ID</param>
	/// <param name="materialSlot">0始まりのModel Material Slot</param>
	void ResetModelMaterial(std::uint64_t modelId, std::uint32_t materialSlot);
	/// <summary>
	/// Modelを描くかを切り替える。
	/// </summary>
	/// <param name="modelId">対象ModelのRuntime ID</param>
	/// <param name="enabled">有効にする場合はtrue</param>
	void SetModelEnabled(std::uint64_t modelId, bool enabled);
	/// <summary>
	/// Modelの位置・回転・拡大を設定する。
	/// </summary>
	/// <param name="modelId">対象ModelのRuntime ID</param>
	/// <param name="transform">新しい位置・向き・大きさ</param>
	void SetModelTransform(std::uint64_t modelId, const Transform &transform);
	/// <summary>
	/// ModelのSlotのMaterialを差し替える。
	/// </summary>
	/// <param name="modelId">対象ModelのRuntime ID</param>
	/// <param name="materialSlot">0始まりのModel Material Slot</param>
	/// <param name="materialId">対象MaterialのRuntime ID</param>
	void SetModelMaterial(std::uint64_t modelId, std::uint32_t materialSlot, std::uint64_t materialId);
	/// <summary>
	/// Modelで再生するAnimationを切り替える。
	/// </summary>
	/// <param name="modelId">対象ModelのRuntime ID</param>
	/// <param name="clipName">再生するAnimation Clip名</param>
	/// <param name="restart">先頭から再開する場合はtrue</param>
	void SetModelAnimation(std::uint64_t modelId, std::string_view clipName, bool restart);
	/// <summary>
	/// Animationの速さと繰り返しを設定する。
	/// </summary>
	/// <param name="modelId">対象ModelのRuntime ID</param>
	/// <param name="loop">Loop再生する場合はtrue</param>
	/// <param name="speed">再生の速さの倍率</param>
	void SetModelAnimationPlayback(std::uint64_t modelId, bool loop, float speed);
	/// <summary>
	/// 現在Clipの指定秒へ移り、切替中の補間と揺れ物を再同期する。
	/// </summary>
	/// <param name="modelId">対象ModelのRuntime ID</param>
	/// <param name="seconds">0以上の有限秒。準備済みClipの終端を超える値は終端へ収める</param>
	void SetModelAnimationTime(std::uint64_t modelId, float seconds);
	/// <summary>
	/// 現在のAnimation時刻でのSkeleton NodeのModel空間位置を取得する。
	/// Skinningと同じ順でNodeのGlobal Transformを組み立て、Root逆行列と正規化を掛けた原点を返す。
	/// </summary>
	/// <param name="modelId">対象ModelのRuntime ID</param>
	/// <param name="nodeName">Skeleton Node名</param>
	/// <param name="outPosition">見つかった場合のModel空間位置</param>
	/// <returns>Model Instanceが生成済みでNodeが見つかった場合はtrueを返す。</returns>
	[[nodiscard]] bool TryGetModelNodePosition(std::uint64_t modelId, std::string_view nodeName, DirectX::XMFLOAT3 &outPosition);
	/// <summary>
	/// 次のClip切り替えから使うCrossfadeの秒数を設定する。0ならカットで切り替える。
	/// </summary>
	/// <param name="modelId">対象ModelのRuntime ID</param>
	/// <param name="seconds">補間にかける秒数</param>
	void SetModelAnimationCrossfade(std::uint64_t modelId, float seconds);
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
	/// 再生中Clipの現在秒と全長を取得する。
	/// </summary>
	/// <param name="modelId">対象ModelのRuntime ID</param>
	/// <returns>現在秒と全長秒の組。繰返し時の現在秒はClip内へ戻る</returns>
	std::pair<double, double> GetModelAnimationClock(std::uint64_t modelId);
	/// <summary>
	/// 繰り返さないClipが最後まで再生されたかを調べる。
	/// </summary>
	/// <param name="modelId">対象ModelのRuntime ID</param>
	/// <returns>条件を満たす場合はtrueを返す。</returns>
	[[nodiscard]] bool IsModelAnimationFinished(std::uint64_t modelId) const;
	/// <summary>
	/// TargetごとのWeightを一括で置き換える。
	/// </summary>
	/// <param name="modelId">対象Model ID</param>
	/// <param name="requests">最大8個の名前とWeight</param>
	void SetModelMorphWeights(std::uint64_t modelId, const std::vector<std::pair<std::string, float>> &requests);
	/// <summary>
	/// 読み込み済みのModelからMorph名を改行区切りで取得する。
	/// </summary>
	/// <param name="modelId">対象Model ID</param>
	/// <returns>UTF-8の名前一覧</returns>
	std::string GetModelMorphNames(std::uint64_t modelId);
	/// <summary>
	/// 表情などのMorphの要求を、分類ごとの再生状態へ渡す。
	/// </summary>
	/// <param name="modelId">対象ModelのRuntime ID</param>
	/// <param name="targetName">Morph Targetの名前</param>
	/// <param name="weight">Morphの重み</param>
	void SetModelMorph(std::uint64_t modelId, std::string_view targetName, float weight);
	/// <summary>
	/// Model Morphsをクリアする。
	/// </summary>
	/// <param name="modelId">対象ModelのRuntime ID</param>
	void ClearModelMorphs(std::uint64_t modelId);
	/// <summary>
	/// 実行時Materialを作り、実行時IDを返す。
	/// </summary>
	/// <returns>作ったMaterialのID</returns>
	std::uint64_t CreateMaterial();
	/// <summary>
	/// Materialを破棄する。
	/// </summary>
	/// <param name="materialId">対象MaterialのRuntime ID</param>
	void DestroyMaterial(std::uint64_t materialId);
	/// <summary>
	/// Materialで使う組み込みのShaderを選ぶ。
	/// </summary>
	/// <param name="materialId">対象MaterialのRuntime ID</param>
	/// <param name="shaderName">組み込みShaderの名前</param>
	void SetMaterialBuiltinShader(std::uint64_t materialId, std::string_view shaderName);
	/// <summary>
	/// Materialの影を描く時のCustom Pixel Shaderを設定する。
	/// </summary>
	/// <param name="materialId">対象MaterialのRuntime ID</param>
	/// <param name="shaderAssetPath">影用shaderAssetのLogical Path</param>
	void SetMaterialCustomShadowShader(std::uint64_t materialId, std::string_view shaderAssetPath);
	/// <summary>
	/// MaterialでCustom ShaderのCSOを使う。
	/// </summary>
	/// <param name="materialId">対象MaterialのRuntime ID</param>
	/// <param name="shaderAssetPath">差し替えるPixel ShaderのCSOのPack内のPath</param>
	void SetMaterialCustomShader(std::uint64_t materialId, std::string_view shaderAssetPath);
	/// <summary>
	/// Materialの名前付きの数値を設定する。
	/// </summary>
	/// <param name="materialId">対象MaterialのRuntime ID</param>
	/// <param name="parameterName">Material Parameter名</param>
	/// <param name="value">設定する値</param>
	void SetMaterialFloat(std::uint64_t materialId, std::string_view parameterName, float value);
	/// <summary>
	/// Material Vector4を設定する。
	/// </summary>
	/// <param name="materialId">対象MaterialのRuntime ID</param>
	/// <param name="parameterName">Material Parameter名</param>
	/// <param name="value">設定する4成分の値</param>
	void SetMaterialVector4(std::uint64_t materialId, std::string_view parameterName,
	                        const std::array<float, 4> &value);
	/// <summary>
	/// Materialの名前付きのTextureを差し替える。
	/// </summary>
	/// <param name="materialId">対象MaterialのRuntime ID</param>
	/// <param name="textureName">MaterialのTexture枠の名前</param>
	/// <param name="texturePath">Texture AssetのPath</param>
	void SetMaterialTexture(std::uint64_t materialId, std::string_view textureName,
	                        const std::filesystem::path &texturePath);
	/// <summary>
	/// Materialを使う面を描くかを切り替える。
	/// </summary>
	/// <param name="materialId">対象MaterialのRuntime ID</param>
	/// <param name="visible">描画対象にする場合はtrue</param>
	void SetMaterialVisible(std::uint64_t materialId, bool visible);
	/// <summary>
	/// 元Slotの質感をどこまで引き継ぐかを設定する。
	/// </summary>
	/// <param name="materialId">対象MaterialのID</param>
	/// <param name="inheritance">引き継ぐ範囲</param>
	void SetMaterialSurfaceInheritance(std::uint64_t materialId, CoreSurfaceInheritance inheritance);
	/// <summary>
	/// 深度テストをするかを設定する。独自PixelShaderのMaterialだけに効く。
	/// </summary>
	/// <param name="materialId">対象MaterialのID</param>
	/// <param name="enabled">深度テストをするならtrue</param>
	void SetMaterialDepthTest(std::uint64_t materialId, bool enabled);
	/// <summary>
	/// 元の合成方法とSlot名で演出の描画対象を制限する。
	/// </summary>
	/// <param name="materialId">対象MaterialのID</param>
	/// <param name="opaqueOnly">元SlotがOpaqueの時だけ表示するか</param>
	/// <param name="excludedSlots">除外する元Slot名</param>
	void SetMaterialSurfaceSelection(std::uint64_t materialId, bool opaqueOnly,
	                                 const std::vector<std::string> &excludedSlots);
	/// <summary>
	/// 再生前にModelまたはFullscreenのPSOをCacheへ用意する。
	/// </summary>
	/// <param name="materialId">対象MaterialのID</param>
	/// <param name="useSkinning">Skinningを使用するか</param>
	/// <param name="usage">Model・Fullscreen・Decalの準備用途</param>
	void PrepareMaterial(std::uint64_t materialId, bool useSkinning, CoreMaterialUsage usage);
	/// <summary>
	/// Materialの合成方法を設定する。
	/// </summary>
	/// <param name="materialId">対象MaterialのID</param>
	/// <param name="blendMode">合成方法</param>
	void SetMaterialBlendMode(std::uint64_t materialId, CoreBlendMode blendMode);
	/// <summary>
	/// Materialのステンシルの比較と書き込みを設定する。
	/// </summary>
	/// <param name="materialId">対象MaterialのID</param>
	/// <param name="stencil">ステンシルの設定</param>
	void SetMaterialStencil(std::uint64_t materialId, const StencilSettings &stencil);
	/// <summary>
	/// Materialの頂点シェーダーを、頂点の種類ごとに差し替える。空のPathで標準へ戻す。
	/// </summary>
	/// <param name="materialId">対象MaterialのID</param>
	/// <param name="kind">頂点の種類（CoreVertexKindの番号）</param>
	/// <param name="shaderPath">Pack内の頂点シェーダーのPath</param>
	void SetMaterialVertexShader(std::uint64_t materialId, UINT kind, std::string_view shaderPath);
	/// <summary>
	/// DrawRenderersで場面以外のCameraから描くためのCameraの一覧を設定する。
	/// </summary>
	/// <param name="cameras">Cameraの一覧。番号1が先頭</param>
	void SetRenderCameras(const std::vector<CoreCameraData> &cameras);
	/// <summary>
	/// 次回Presentから使用する垂直同期を設定する。
	/// </summary>
	/// <param name="enabled">有効ならtrue</param>
	void SetVSync(bool enabled);
	/// <summary>
	/// Presentが参照する垂直同期を取得する。
	/// </summary>
	/// <returns>有効ならtrue</returns>
	bool GetVSync() const;
	/// <summary>
	/// 場面の表示を設定する。
	/// </summary>
	/// <param name="view">表示</param>
	void SetSceneView(CoreSceneView view) { m_sceneView = view; }
	/// <summary>
	/// 今の場面の表示を取得する。
	/// </summary>
	/// <returns>表示</returns>
	CoreSceneView GetSceneView() const { return m_sceneView; }
	/// <summary>
	/// 今のFrameでBloomを掛けるか返す。値を見る表示では、色がにじまないよう掛けない。
	/// </summary>
	/// <returns>掛けるならtrue</returns>
	bool BloomActive() const { return m_bloomEnabled && m_sceneView == CoreSceneView_Lit; }
	/// <summary>
	/// 画面に描くSpriteを作り、実行時IDを返す。
	/// </summary>
	/// <param name="texturePath">Texture AssetのPath</param>
	/// <param name="spriteData">Spriteへ適用する描画Data</param>
	/// <returns>作ったSpriteのID</returns>
	std::uint64_t CreateSprite(const std::filesystem::path &texturePath, const CoreSpriteData &spriteData);
	/// <summary>
	/// Spriteの位置・大きさ・色・塗る割合を変える。
	/// </summary>
	/// <param name="spriteId">対象SpriteのRuntime ID</param>
	/// <param name="spriteData">Spriteへ適用する描画Data</param>
	void SetSpriteData(std::uint64_t spriteId, const CoreSpriteData &spriteData);
	/// <summary>
	/// Spriteを描くPixel Shaderを差し替える。空なら標準へ戻す。
	/// </summary>
	/// <param name="spriteId">対象SpriteのRuntime ID</param>
	/// <param name="shaderPath">Pixel ShaderのCSOのPack内のPath</param>
	void SetSpriteShader(std::uint64_t spriteId, const std::wstring &shaderPath);
	/// <summary>
	/// Spriteの差し替えたPixel Shaderへ渡す値を変える。
	/// </summary>
	/// <param name="spriteId">対象SpriteのRuntime ID</param>
	/// <param name="values">float4を並べた値</param>
	/// <param name="vectorCount">float4の数</param>
	void SetSpriteShaderParameters(std::uint64_t spriteId, const float *values, std::uint32_t vectorCount);
	/// <summary>
	/// Spriteを破棄する。
	/// </summary>
	/// <param name="spriteId">対象SpriteのRuntime ID</param>
	void DestroySprite(std::uint64_t spriteId);
	/// <summary>
	/// 準備済みのFontからGPUのAtlasを作り、実行時IDを返す。
	/// </summary>
	/// <param name="fontData">Font生成に使用する設定Data</param>
	/// <returns>作ったFontのID</returns>
	std::uint64_t CreateFontResource(const CoreFontCreateData &fontData);
	/// <summary>
	/// Fontを破棄する。
	/// </summary>
	/// <param name="fontId">対象FontのRuntime ID</param>
	void DestroyFont(std::uint64_t fontId);
	/// <summary>
	/// Fontに対応するTextをStoreへ生成する。
	/// </summary>
	/// <param name="fontId">参照するFontのID</param>
	/// <param name="text">表示する文字列</param>
	/// <param name="textData">文字の表示設定</param>
	/// <returns>生成したTextのID</returns>
	std::uint64_t CreateText(std::uint64_t fontId, std::string_view text, const CoreTextData &textData);
	/// <summary>
	/// Textの文字列を更新する。
	/// </summary>
	/// <param name="textId">更新するText</param>
	/// <param name="text">新しい文字列</param>
	void SetTextContent(std::uint64_t textId, std::string_view text);
	/// <summary>
	/// Textの表示設定を更新する。
	/// </summary>
	/// <param name="textId">更新するText</param>
	/// <param name="textData">新しい表示設定</param>
	void SetTextData(std::uint64_t textId, const CoreTextData &textData);
	/// <summary>
	/// Textを破棄しFontへの参照を解除する。
	/// </summary>
	/// <param name="textId">破棄するText</param>
	void DestroyText(std::uint64_t textId);
	/// <summary>
	/// 平行光かPoint / Spot Lightを作り、実行時IDを返す。
	/// </summary>
	/// <param name="lightData">Lightへ適用する描画Data</param>
	/// <returns>作ったLightのID</returns>
	std::uint64_t CreateLight(const CoreLightData &lightData);
	/// <summary>
	/// Lightの色・強さ・向き・範囲を変える。
	/// </summary>
	/// <param name="lightId">対象LightのRuntime ID</param>
	/// <param name="lightData">Lightへ適用する描画Data</param>
	void SetLightData(std::uint64_t lightId, const CoreLightData &lightData);
	/// <summary>
	/// Lightを点けるか消すかを切り替える。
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
	/// 対象のSizeを変更する。
	/// </summary>
	/// <param name="width">対象の横幅</param>
	/// <param name="height">対象の縦幅</param>
	void Resize(UINT width, UINT height);
	/// <summary>
	/// GPUがこのBack Bufferを使い終わるのを待ち、画面の上のUI・粒・定数を今のFrameの値にする。
	/// </summary>
	/// <returns>現在のFrameContextを返す。</returns>
	FrameContext &BeginFrame();
	/// <summary>
	/// Command AllocatorとCommand Listを開き、描画の記録を始める。
	/// </summary>
	/// <param name="frameContext">現在FrameのCommand AllocatorとFence状態</param>
	void BeginCommandRecording(FrameContext &frameContext);
	/// <summary>
	/// 全Passで共通のRoot SignatureとDescriptor Heapを設定する。
	/// </summary>
	void SetCommonGraphicsState();
	/// <summary>
	/// 記録を閉じてGPUへ送り、表示して次のBack Bufferへ進む。
	/// </summary>
	/// <param name="frameContext">現在FrameのCommand AllocatorとFence状態</param>
	void EndFrame(FrameContext &frameContext);
	/// <summary>
	/// 指定D3D12 ResourceへBarrierを記録してResource Stateを遷移する。
	/// </summary>
	/// <param name="resource">状態を移すResource</param>
	/// <param name="stateBefore">Resource Barrier前のD3D12 Resource State</param>
	/// <param name="stateAfter">Resource Barrier後のD3D12 Resource State</param>
	void TransitionResource(ID3D12Resource *resource, D3D12_RESOURCE_STATES stateBefore,
	                        D3D12_RESOURCE_STATES stateAfter);
	/// <summary>
	/// 今のBack BufferのRender Target Viewを返す。
	/// </summary>
	/// <returns>取得したCurrentBackBufferRtvHandleを返す。</returns>
	D3D12_CPU_DESCRIPTOR_HANDLE GetCurrentBackBufferRtvHandle() const;
	/// <summary>
	/// 平行光から見た深度を、影の3段のMapへ描く。
	/// </summary>
	void DrawShadowMapPass();
	/// <summary>
	/// ゲーム側が並べたパスを順に実行して1Frameを描く。
	/// </summary>
	void ExecuteRenderPasses();
	/// <summary>
	/// HDRの場面の描画先と深度を消して描画先にする。
	/// </summary>
	/// <param name="step">実行するパス</param>
	void RunBeginScenePass(const RenderPassStep &step);
	/// <summary>
	/// 空（Skybox）を場面へ描く。
	/// </summary>
	/// <param name="step">実行するパス</param>
	void RunSkyPass(const RenderPassStep &step);
	/// <summary>
	/// パスの段に属する不透明のModelを描く。
	/// </summary>
	/// <param name="step">実行するパス</param>
	void RunOpaqueModelsPass(const RenderPassStep &step);
	/// <summary>
	/// 半透明・加算のModelを場面へ描く。
	/// </summary>
	/// <param name="step">実行するパス</param>
	void RunTransparentModelsPass(const RenderPassStep &step);
	/// <summary>
	/// 場面の描画を終え、場面の色を読める状態にする。
	/// </summary>
	/// <param name="step">実行するパス</param>
	void RunEndScenePass(const RenderPassStep &step);
	/// <summary>
	/// Back Bufferを消して描画先にする。
	/// </summary>
	/// <param name="step">実行するパス</param>
	void RunBeginScreenPass(const RenderPassStep &step);
	/// <summary>
	/// 場面の色にBloomを重ねて、描画先（無ければBack Buffer）へ描く。
	/// </summary>
	/// <param name="step">実行するパス</param>
	void RunComposeScenePass(const RenderPassStep &step);
	/// <summary>
	/// SpriteとTextを画面へ描く。
	/// </summary>
	/// <param name="step">実行するパス</param>
	void RunSpritesPass(const RenderPassStep &step);
	/// <summary>
	/// Debug UIを表示中なら画面へ描く。
	/// </summary>
	/// <param name="step">実行するパス</param>
	void RunDebugUiPass(const RenderPassStep &step);
	/// <summary>
	/// 画面の描画を終え、表示できる状態にする。
	/// </summary>
	/// <param name="step">実行するパス</param>
	void RunEndScreenPass(const RenderPassStep &step);
	/// <summary>
	/// 汎用の命令の描画先を切り替え、指定に応じて色と深度を消す。
	/// </summary>
	/// <param name="step">実行するパス</param>
	void RunSetRenderTargetPass(const RenderPassStep &step);
	/// <summary>
	/// Materialの全画面Shaderを描画先へ掛ける。場面の色へ掛ける時は、場面の色を読み替える形で描く。
	/// </summary>
	/// <param name="step">実行するパス</param>
	void RunBlitPass(const RenderPassStep &step);
	/// <summary>
	/// レイヤーの不透明のModelを今の描画先へ描く。Materialがあれば、そのShaderと値で描く。
	/// </summary>
	/// <param name="step">実行するパス</param>
	void RunDrawRenderersPass(const RenderPassStep &step);
	/// <summary>
	/// 汎用の命令の描画先を既定へ戻し、ゲーム側の描画先をShaderから読める状態へ戻す。
	/// </summary>
	void EndGenericRenderTarget();
	/// <summary>
	/// 今の描画先（ゲーム側の描画先、場面の色と深度、Back Bufferと場面の深度）を結び付け、その形を覚える。
	/// </summary>
	void BindCurrentRenderTarget();
	/// <summary>
	/// 描画先の色の形を返す。
	/// </summary>
	/// <param name="renderTexture">描画先</param>
	/// <returns>色1枚と深度の形</returns>
	[[nodiscard]] static RenderTargetLayout LayoutOf(const RenderTextureResource &renderTexture);
	/// <summary>
	/// 場面（HDRの色と場面の深度）の形を返す。
	/// </summary>
	/// <returns>場面の形</returns>
	[[nodiscard]] static RenderTargetLayout SceneTargetLayout() noexcept;
	/// <summary>
	/// 画面（Back Bufferと場面の深度）の形を返す。
	/// </summary>
	/// <returns>画面の形</returns>
	[[nodiscard]] static RenderTargetLayout ScreenTargetLayout() noexcept;
	/// <summary>
	/// 描画先の大きさのViewportを返す。
	/// </summary>
	/// <param name="renderTexture">描画先</param>
	/// <returns>Viewport</returns>
	[[nodiscard]] static D3D12_VIEWPORT ViewportOf(const RenderTextureResource &renderTexture);
	/// <summary>
	/// 描画先の大きさのScissorを返す。
	/// </summary>
	/// <param name="renderTexture">描画先</param>
	/// <returns>Scissor</returns>
	[[nodiscard]] static D3D12_RECT ScissorOf(const RenderTextureResource &renderTexture);
	/// <summary>
	/// DrawRenderersのCameraの番号から、描く時のView行列・投影行列・位置を決める。0なら場面のCamera。
	/// </summary>
	/// <param name="camera">Cameraの番号</param>
	/// <param name="aspectRatio">描画先の縦横比</param>
	void BeginDrawCamera(std::uint32_t camera, float aspectRatio);
	/// <summary>
	/// パスのModelの場面の定数を結び付ける。場面以外のCameraで描く間は、そのCameraの定数を作って結ぶ。
	/// </summary>
	/// <param name="model">描くModel</param>
	/// <param name="passIndex">パスの番号</param>
	void BindModelConstants(const ModelInstance &model, UINT passIndex);
	/// <summary>
	/// Instancingの群の場面の定数を結び付ける。場面以外のCameraで描く間は、そのCameraの定数を作って結ぶ。
	/// </summary>
	/// <param name="group">描く群</param>
	void BindGroupConstants(const InstancedModelGroup &group);
	/// <summary>
	/// パスのWorld行列（本体のWorldへ拡大と位置のずれを足した物）を返す。
	/// </summary>
	/// <param name="model">対象Model</param>
	/// <param name="passIndex">パスの番号</param>
	/// <returns>World行列</returns>
	[[nodiscard]] DirectX::XMMATRIX PassWorldMatrix(const ModelInstance &model, UINT passIndex) const;
	/// <summary>
	/// パスが属するレイヤーを返す。パスの指定が0ならModelのレイヤー。
	/// </summary>
	/// <param name="model">対象Model</param>
	/// <param name="passIndex">パスの番号</param>
	/// <returns>レイヤーのビットの組</returns>
	[[nodiscard]] static std::uint32_t PassLayers(const ModelInstance &model, UINT passIndex) noexcept;
	/// <summary>
	/// Pack内のShaderのバイト列を読み、Pathごとに使い回す。
	/// </summary>
	/// <param name="path">ShaderのPath</param>
	/// <returns>バイト列</returns>
	const std::vector<std::uint8_t> &LoadShaderBytecode(const std::filesystem::path &path);
	/// <summary>
	/// ゲーム側の描画先を探す。
	/// </summary>
	/// <param name="renderTextureId">描画先の実行時ID</param>
	/// <returns>見つかった描画先、またはnullptr</returns>
	RenderTextureResource *FindRenderTexture(std::uint64_t renderTextureId);
	/// <summary>
	/// ゲーム側の描画先の色・深度・Viewを、今の画面の大きさで作る。
	/// </summary>
	/// <param name="renderTexture">作る描画先</param>
	void CreateRenderTextureResources(RenderTextureResource &renderTexture);
	/// <summary>
	/// 画面の大きさが変わった時に、ゲーム側の描画先をすべて作り直す。
	/// </summary>
	void RecreateRenderTextures();
	/// <summary>
	/// Materialの任意名のTexture枠を、space1のt0から順に結び付ける。独自Shaderでも枠も無いMaterialでは何もしない。
	/// </summary>
	/// <param name="material">描くMaterial</param>
	void BindCustomTextures(const Material &material);
	/// <summary>
	/// 任意名のTexture枠を名前で探し、無ければ末尾へ足す。枠の番号は登録順。
	/// </summary>
	/// <param name="material">枠を持つMaterial</param>
	/// <param name="name">小文字にした枠の名前</param>
	/// <returns>見つけたか足した枠</returns>
	static MaterialCustomTexture &FindOrAddCustomTexture(Material &material, const std::string &name);
	/// <summary>
	/// Runtime Materialを探す。無ければnullptrを返す（パスの並びに残ったMaterialが先に破棄された時に使う）。
	/// </summary>
	/// <param name="materialId">対象MaterialのRuntime ID</param>
	/// <returns>見つかったMaterial、またはnullptr</returns>
	const RuntimeMaterialResource *TryFindRuntimeMaterial(std::uint64_t materialId) const;
	/// <summary>
	/// 全画面のMaterialを描画先の形・ステンシル・合成で描くPipeline Stateを返す。作ったものは使い回す。
	/// </summary>
	/// <param name="material">描くMaterial</param>
	/// <param name="target">描画先の形</param>
	/// <param name="blendMode">合成の方法</param>
	/// <returns>Pipeline State</returns>
	ID3D12PipelineState *ResolveBlitPipelineState(const RuntimeMaterialResource &material, const RenderTargetLayout &target,
	                                              BlendMode blendMode);
	/// <summary>
	/// 場面の合成（Bloomの有無）を描画先の形で描くPipeline Stateを返す。画面へ描く時は標準の物を使う。
	/// </summary>
	/// <param name="bloom">Bloomを重ねるならtrue</param>
	/// <param name="target">描画先の形</param>
	/// <returns>Pipeline State</returns>
	ID3D12PipelineState *ResolveComposePipelineState(bool bloom, const RenderTargetLayout &target);
	/// <summary>
	/// パスの層のデカールを、場面または画面へ投影する。
	/// </summary>
	/// <param name="step">実行するパス</param>
	void RunDecalsPass(const RenderPassStep &step);
	/// <summary>
	/// 不透明面だけへ背景の深度で霧を重ね、透過演出の描画先を戻す。
	/// </summary>
	void DrawFogPass();
	/// <summary>
	/// その段の深度を使う物（最後の段は後描画の投影、どの段もそれを読むMaterial）があるFrameだけ、ここまでの不透明面の深度を写す。
	/// </summary>
	/// <param name="stage">段の番号</param>
	void CaptureLayerDepth(std::uint32_t stage);
	/// <summary>
	/// 属するレイヤーから、不透明面を描く段の番号を返す。どの段のレイヤーにも入らなければ-1（全ての段の後に描く）。
	/// </summary>
	/// <param name="layers">属するレイヤー（ビットの組）</param>
	/// <returns>段の番号、または-1</returns>
	[[nodiscard]] int LayerDepthStage(std::uint32_t layers) const noexcept;
	/// <summary>
	/// 有効なModelのどれかが、その段のレイヤーの深度を読むMaterialで描かれるかを返す。
	/// </summary>
	/// <param name="stage">段の番号</param>
	/// <returns>読むModelがあればtrue</returns>
	[[nodiscard]] bool AnyModelReadsLayerDepth(std::uint32_t stage) const;
	/// <summary>
	/// 段のレイヤーの深度のSRVを返す。
	/// </summary>
	/// <param name="stage">段の番号</param>
	/// <returns>GPUから読むHandle</returns>
	[[nodiscard]] D3D12_GPU_DESCRIPTOR_HANDLE LayerDepthSrv(std::uint32_t stage) const noexcept;
	/// <summary>
	/// Heapの末尾に予約した描画先などのViewの番号を返す。Heapの大きさは設定のTextureの数で変わる。
	/// </summary>
	/// <param name="slotFromEnd">Heapの末尾からの位置（1が最後）</param>
	/// <returns>Heap内の番号</returns>
	[[nodiscard]] UINT ReservedSrvIndex(UINT slotFromEnd) const noexcept;
	/// <summary>
	/// レイヤーのデカールを、共通の深度復元とMaterialのPSOで合成する。
	/// </summary>
	/// <param name="layers">投影するレイヤー（ビットの組）</param>
	/// <param name="target">合成先のRTV</param>
	/// <param name="hdrTarget">合成先がHDRの場面ならtrue</param>
	void DrawDecalPass(std::uint32_t layers, D3D12_CPU_DESCRIPTOR_HANDLE target, bool hdrTarget);
	/// <summary>
	/// 明るい所の抜き出し・横と縦のぼかしを描く。
	/// </summary>
	void DrawBloomPass();
	/// <summary>
	/// Effekseer EffectをScene Color・Scene Depthへ描画する。Bloomの前なので発光はBloomに乗る。
	/// </summary>
	void DrawEffekseerPass();
	/// <summary>
	/// 粒をTextureと合成方法の組ごとにまとめて描く。
	/// </summary>
	void DrawParticlePass();
	/// <summary>
	/// 物理の形とRaycastの線を描く。
	/// </summary>
	void DrawPhysicsDebugPass();
	/// <summary>
	/// 1つの全画面効果を、描画先へ描く。
	/// </summary>
	/// <param name="renderTarget">Resource Barrier対象のRender Target</param>
	/// <param name="rtvHandle">描き込む先のRender Target View</param>
	/// <param name="pipelineState">DrawでBindするPipeline State Object</param>
	/// <param name="sourceSrvHandle">読む元のTextureのView</param>
	/// <param name="secondSourceSrvHandle">2つ目に読む元のTextureのView</param>
	/// <param name="fullscreenConstants">Fullscreen Passへ渡すRoot Constant値</param>
	void DrawPostEffectPass(ID3D12Resource *renderTarget, D3D12_CPU_DESCRIPTOR_HANDLE rtvHandle,
	                        ID3D12PipelineState *pipelineState, D3D12_GPU_DESCRIPTOR_HANDLE sourceSrvHandle,
	                        D3D12_GPU_DESCRIPTOR_HANDLE secondSourceSrvHandle,
	                        const MaterialConstants &fullscreenConstants);
	/// <summary>
	/// 合成方法とDecalを受けるかが同じModelを描く。
	/// </summary>
	/// <param name="blendMode">適用するOpaque / Transparent / Additive Blend Mode</param>
	/// <param name="stage">不透明Passで描く段の番号。-1なら全ての段の後に描く（どの段のレイヤーにも入らない面）</param>
	void DrawModelPass(BlendMode blendMode, int stage = 0, std::uint32_t layers = 0xFFFFFFFFu);
	/// <summary>
	/// 半透明と加算のSub Meshを、Cameraから遠い順に並べる。同じ距離ならModelの登録順、
	/// 画面効果の後に描く層ではOpaqueの本体を先にし、その上へ元の透明・加算のSlotを重ねる。
	/// 描く層の外のModelは距離を負にして、描く時に飛ばす。
	/// </summary>
	/// <param name="layers">描くレイヤー</param>
	/// <param name="order">描くパスの順番。nulloptなら全ての順番</param>
	/// <param name="eye">距離を測るCameraの位置</param>
	void SortNonOpaqueModelDrawItems(std::uint32_t layers, std::optional<std::int32_t> order, const DirectX::XMFLOAT3 &eye);
	/// <summary>
	/// 不透明のModelを描く。描く段と、パスの描く順番で対象を選ぶ。
	/// </summary>
	/// <param name="stage">描く段の番号。-1なら全ての段の後に描く面</param>
	/// <param name="order">パスの描く順番。nulloptなら全ての順番</param>
	/// <param name="layers">描くレイヤー</param>
	void DrawOpaqueModels(std::optional<int> stage, std::optional<std::int32_t> order, std::uint32_t layers);
	/// <summary>
	/// 段で描く不透明面と、順番を指定した半透明のパスの、描く順番を小さい順に集める。順番0（通常）は必ず含める。
	/// </summary>
	/// <param name="stage">描く段の番号。-1なら全ての段の後</param>
	/// <param name="layers">描くレイヤー</param>
	/// <returns>描く順番の一覧（小さい順）</returns>
	[[nodiscard]] std::vector<std::int32_t> CollectDrawOrders(int stage, std::uint32_t layers) const;
	/// <summary>
	/// Modelのパスを描くかを返す。本体（番号0）はModelの有効・無効、重ねるパスはパスの有効・無効にも従う。
	/// </summary>
	/// <param name="model">対象Model</param>
	/// <param name="passIndex">パスの番号</param>
	/// <returns>描くならtrue</returns>
	[[nodiscard]] bool IsPassDrawn(const ModelInstance &model, UINT passIndex) const;
	/// <summary>
	/// 半透明の描く項目が、この層・順番で描くパスかを返す。
	/// </summary>
	/// <param name="drawItem">半透明の描く項目</param>
	/// <param name="layers">描くレイヤー</param>
	/// <param name="order">描くパスの順番。nulloptなら全ての順番</param>
	/// <returns>描くならtrue</returns>
	[[nodiscard]] bool IsNonOpaqueItemInPass(const ModelSubMeshDrawItem &drawItem, std::uint32_t layers,
	                                         std::optional<std::int32_t> order) const;
	/// <summary>
	/// パスの場面の定数のGPU位置を返す。
	/// </summary>
	/// <param name="model">対象Model</param>
	/// <param name="passIndex">パスの番号</param>
	/// <returns>定数のGPU位置</returns>
	[[nodiscard]] D3D12_GPU_VIRTUAL_ADDRESS PassConstantBufferAddress(const ModelInstance &model, UINT passIndex) const;
	/// <summary>
	/// 半透明と加算のModelを、奥から順に描く。
	/// </summary>
	/// <param name="layers">描くレイヤー</param>
	/// <param name="order">描くパスの順番。nulloptなら全ての順番</param>
	/// <param name="instanced">Instancingの半透明の群も描くならtrue</param>
	void DrawNonOpaqueModelPass(std::uint32_t layers, std::optional<std::int32_t> order, bool instanced);
	/// <summary>
	/// Sub MeshのMorphの重みを、Shaderへ渡す定数にする。
	/// </summary>
	/// <param name="subMesh">Material解決対象SubMesh</param>
	/// <param name="morphTargetNames">Modelが保持するMorph Target名一覧</param>
	/// <param name="morphPlayback">保持・復元するMorph Playback状態</param>
	void SetMorphTargetConstants(const SubMesh &subMesh, const std::vector<std::string> &morphTargetNames,
	                             const MorphPlaybackState &morphPlayback);
	/// <summary>
	/// Sub Meshを1つ、そのMaterialで描く。
	/// </summary>
	/// <param name="subMesh">Material解決対象SubMesh</param>
	/// <param name="material">描くSub MeshのMaterial</param>
	/// <param name="useSkinning">Skinning機能を有効にする場合はtrue</param>
	/// <param name="useInstancing">Instancing機能を有効にする場合はtrue</param>
	/// <param name="morphTargetNames">Modelが保持するMorph Target名一覧</param>
	/// <param name="morphPlayback">保持・復元するMorph Playback状態</param>
	void DrawSubMesh(const SubMesh &subMesh, const DrawMaterial &material, bool useSkinning, bool useInstancing,
	                 const std::vector<std::string> &morphTargetNames, const MorphPlaybackState &morphPlayback);
	/// <summary>
	/// 固定MeshのGroupをPassの近い側から並べ、画面外だけのGroupを外す。
	/// </summary>
	/// <param name="shadow">Lightの範囲を使うか</param>
	/// <returns>描くGroupのIndex一覧</returns>
	std::vector<UINT> VisibleInstanceGroups(bool shadow) const;
	/// <summary>
	/// 可視個体の連続範囲だけを固定Instance Bufferから描く。
	/// </summary>
	/// <param name="group">描画条件と可視範囲</param>
	/// <param name="subMesh">描くMesh</param>
	/// <param name="shadow">Lightの可視範囲を使うか</param>
	void DrawVisibleInstances(const InstancedModelGroup &group, const SubMesh &subMesh, bool shadow);
	/// <summary>
	/// 固定Bufferへ収録した非変形の不透明配置かを判定する。
	/// </summary>
	/// <param name="group">描画する配置群</param>
	/// <returns>静止影へ分けられる場合はtrue</returns>
	bool IsStaticShadowCaster(const InstancedModelGroup &group) const;
	/// <summary>
	/// 固定配置のGeometryと影の切り抜きに使う値を比較用Dataへまとめる。
	/// </summary>
	/// <returns>Hash衝突のない正確な前回比較用Data</returns>
	std::vector<std::uint8_t> StaticShadowCasterKey() const;
	/// <summary>
	/// 固定配置の影、または当Frameで動く配置の影を描画する。
	/// </summary>
	/// <param name="staticCasters">固定GPU Bufferの非変形配置だけを描くか</param>
	void DrawInstancedShadowPass(bool staticCasters = false);
	/// <summary>
	/// 通常描画と同じAlpha閾値とTextureを影の切り抜きへ渡す。
	/// </summary>
	/// <param name="material">解決済みの描画Material</param>
	/// <param name="skinning">骨変形を使うか</param>
	/// <param name="instancing">Instance用の頂点入力を使うか</param>
	void BindShadowMaterial(const DrawMaterial &material, bool skinning, bool instancing);
	/// <summary>
	/// Materialの影用Custom Pixel ShaderからPSOを作り、Path・Skinning・Instancingごとに再利用する。
	/// </summary>
	/// <param name="material">影用Shaderを指定したMaterial</param>
	/// <param name="skinning">Skinningする場合はtrue</param>
	/// <param name="instancing">Instancingする場合はtrue</param>
	/// <returns>Cacheが所有するPSO</returns>
	ID3D12PipelineState *ResolveCustomShadowPipelineState(const Material &material, bool skinning, bool instancing);
	/// <summary>
	/// 不透明のInstancingの群を、見えている個体だけ描く。
	/// </summary>
	/// <param name="stage">描く段の番号。-1なら全ての段の後に描く配置群。nulloptなら段を問わない</param>
	/// <param name="layers">描くレイヤー</param>
	void DrawInstancedModelPass(std::optional<int> stage, std::uint32_t layers);
	/// <summary>
	/// 半透明と加算のInstancingの群を描く。
	/// </summary>
	/// <param name="layers">描くレイヤー</param>
	void DrawNonOpaqueInstancedModelPass(std::uint32_t layers);
	/// <summary>
	/// Instancingしない影を落とすModelを、影のMapへ描く。
	/// </summary>
	void DrawNonInstancedShadowPass();
	/// <summary>
	/// Instancingしない、合成方法とDecalを受けるかが同じModelを描く。
	/// </summary>
	/// <param name="blendMode">適用するOpaque / Transparent / Additive Blend Mode</param>
	/// <param name="stage">描く段の番号。-1なら全ての段の後に描く面。nulloptなら段を問わない。透過面では使わない</param>
	/// <param name="layers">描くレイヤー</param>
	void DrawNonInstancedModelPass(BlendMode blendMode, std::optional<int> stage, std::uint32_t layers);
	/// <summary>
	/// 画面全体を覆う三角形を描く。
	/// </summary>
	/// <param name="scissor">部分描画の矩形。nullは描画範囲の全体</param>
	/// <param name="viewport">描画範囲。nullは画面全体</param>
	void DrawFullscreenQuad(const D3D12_RECT *scissor = nullptr, const D3D12_VIEWPORT *viewport = nullptr);
	/// <summary>
	/// 同一Import Modelの表示Poseを固定先へ複写する。
	/// </summary>
	/// <param name="destinationId">SwayとInstancingを使用しない固定先</param>
	/// <param name="sourceId">取得元のRuntime ID</param>
	void CopyModelPoseFrom(std::uint64_t destinationId, std::uint64_t sourceId);
	/// <summary>
	/// Modelのパス（番号0が本体、1以降は同じ姿勢のまま重ねて描くパス）の設定をResource再構築なしで変える。
	/// </summary>
	/// <param name="modelId">対象Model ID</param>
	/// <param name="passIndex">パスの番号</param>
	/// <param name="pass">パスの設定（元Slotの非表示は別の関数で設定する）</param>
	void SetModelPass(std::uint64_t modelId, std::uint32_t passIndex, const ModelPassState &pass);
	/// <summary>
	/// Modelのパスで描かない元Slotを設定する。
	/// </summary>
	/// <param name="modelId">対象Model ID</param>
	/// <param name="passIndex">パスの番号</param>
	/// <param name="slots">描かない元Slot名</param>
	void SetModelPassHiddenSourceSlots(std::uint64_t modelId, std::uint32_t passIndex, const std::vector<std::string> &slots);
	/// <summary>
	/// 属するレイヤーを保持し、通常Modelは即時、Instanced Modelは次の再構築で描画群を分ける。
	/// </summary>
	/// <param name="modelId">対象Model ID</param>
	/// <param name="layers">属するレイヤー（ビットの組）</param>
	void SetModelLayers(std::uint64_t modelId, std::uint32_t layers);
	/// <summary>
	/// 描画パイプラインのパスの並びを検証して設定する。不透明の段とレイヤーの深度の数も並びから決まる。
	/// </summary>
	/// <param name="passes">パスの並び</param>
	/// <param name="count">パスの数</param>
	void SetRenderPasses(const RenderPassCommand *passes, std::uint32_t count);
	/// <summary>
	/// ゲーム側の描画先を作る。大きさが0なら画面の大きさに倍率を掛け、画面の大きさが変わると作り直す。
	/// </summary>
	/// <param name="desc">大きさと形式</param>
	/// <returns>描画先の実行時ID</returns>
	std::uint64_t CreateRenderTexture(const CoreRenderTextureDesc &desc);
	/// <summary>
	/// ゲーム側の描画先を破棄する。GPUが使い終えるのを待ってから解放する。
	/// </summary>
	/// <param name="renderTextureId">描画先の実行時ID</param>
	void DestroyRenderTexture(std::uint64_t renderTextureId);
	/// <summary>
	/// MaterialのTexture枠へ、ゲーム側の描画先を割り当てる。描画先は描く時に引くので、Modelの作り直しは要らない。
	/// </summary>
	/// <param name="materialId">対象MaterialのRuntime ID</param>
	/// <param name="textureName">枠の名前</param>
	/// <param name="renderTextureId">読む描画先の実行時ID</param>
	void SetMaterialRenderTexture(std::uint64_t materialId, std::string_view textureName, std::uint64_t renderTextureId);
	/// <summary>
	/// Materialが読むレイヤーの深度を設定する。読むMaterialで描くModelがあるFrameはその段の深度を写す。
	/// </summary>
	/// <param name="materialId">対象MaterialのID</param>
	/// <param name="stages">読む段の番号のビットの組（段0がt7）</param>
	void SetMaterialLayerDepthReads(std::uint64_t materialId, std::uint32_t stages);
	/// <summary>
	/// Modelが平行光源の影を落とすかを設定する。
	/// </summary>
	/// <param name="modelId">対象Model ID</param>
	/// <param name="castsShadows">影を落とすか</param>
	void SetModelCastsShadows(std::uint64_t modelId, bool castsShadows);
	/// <summary>
	/// 固定Pose以外のAnimationを進める。
	/// </summary>
	/// <param name="deltaSeconds">前Frameからの経過秒数</param>
	void UpdateAnimations(double deltaSeconds);
	/// <summary>
	/// Tearing Enabledかどうかを確認する。
	/// </summary>
	/// <returns>条件を満たす場合はtrueを返す。</returns>
	bool IsTearingEnabled() const;
	/// <summary>
	/// 所有するResourceを終了処理して解放する。
	/// </summary>
	void Shutdown();
	/// <summary>
	/// Effekseer Systemを参照する。所有権はRendererに残る。
	/// </summary>
	/// <returns>Effekseer Systemへの参照</returns>
	EffekseerSystem &Effekseer();

private:
	/// <summary>
	/// 実行時IDのModelの個体を返す。まだ個体を作っていない（再構築待ちの）Modelはnullptrを返す。
	/// </summary>
	/// <param name="modelId">対象ModelのRuntime ID</param>
	/// <returns>個体。無ければnullptr</returns>
	[[nodiscard]] ModelInstance *FindModelInstance(std::uint64_t modelId);
	/// <summary>
	/// 実行時IDのModelの個体を返す。まだ個体を作っていない（再構築待ちの）Modelはnullptrを返す。
	/// </summary>
	/// <param name="modelId">対象ModelのRuntime ID</param>
	/// <returns>個体。無ければnullptr</returns>
	[[nodiscard]] const ModelInstance *FindModelInstance(std::uint64_t modelId) const;
	/// <summary>
	/// 実行時IDからModelの定義を引く。
	/// </summary>
	/// <param name="modelId">対象ModelのRuntime ID</param>
	/// <returns>検索したRuntime Model Definitionを返す。</returns>
	RuntimeModelDefinition &FindRuntimeModelDefinition(std::uint64_t modelId);
	/// <summary>
	/// Runtime Materialを検索する。
	/// </summary>
	/// <param name="materialId">対象MaterialのRuntime ID</param>
	/// <returns>検索したRuntime Materialを返す。</returns>
	RuntimeMaterialResource &FindRuntimeMaterial(std::uint64_t materialId);
	/// <summary>
	/// Runtime Materialを検索する。
	/// </summary>
	/// <param name="materialId">対象MaterialのRuntime ID</param>
	/// <returns>検索したRuntime Materialを返す。</returns>
	const RuntimeMaterialResource &FindRuntimeMaterial(std::uint64_t materialId) const;
	/// <summary>
	/// 描く個体がSlotのMaterialを上書きしていればそれを、無ければModelのMaterialを返す。
	/// </summary>
	/// <param name="source">描く個体（Slotごとの上書きMaterialを持つ）</param>
	/// <param name="subMesh">Material解決対象SubMesh</param>
	/// <returns>解決したMaterialを返す。</returns>
	template <typename RenderSource>
	const Material &ResolveMaterial(const RenderSource &source, const SubMesh &subMesh) const;
	/// <summary>
	/// Instance固有の色・Alpha・合成を描画用のMaterialコピーへ適用する。
	/// </summary>
	/// <param name="model">描画対象Instance</param>
	/// <param name="passIndex">描くパスの番号。0が本体</param>
	/// <param name="subMesh">Material Slotを持つSubMesh</param>
	/// <returns>共有Assetを変更しない描画用Material</returns>
	DrawMaterial ResolveMaterial(const ModelInstance &model, UINT passIndex, const SubMesh &subMesh) const;
	/// <summary>
	/// Materialと頂点の種類（Skinning・Instancing）と合成方法から、使うPipeline Stateを選ぶ。
	/// </summary>
	/// <param name="material">Pipeline Stateを選ぶMaterial</param>
	/// <param name="useSkinning">Skinning機能を有効にする場合はtrue</param>
	/// <param name="useInstancing">Instancing機能を有効にする場合はtrue</param>
	/// <param name="blendMode">適用するOpaque / Transparent / Additive Blend Mode</param>
	/// <returns>使うPipeline State</returns>
	ID3D12PipelineState *ResolveModelPipelineState(const Material &material, bool useSkinning, bool useInstancing,
	                                               BlendMode blendMode);
	/// <summary>
	/// FullscreenのPSOを初回だけ作り、以降はCacheから返す。
	/// </summary>
	/// <param name="material">対象Material</param>
	/// <param name="decal">MaterialのAlpha / 加算合成で投影するか</param>
	/// <param name="hdrTarget">投影のHDR / LDR出力形式</param>
	/// <returns>Cacheが所有するPSO</returns>
	ComPtr<ID3D12PipelineState> ResolveFullscreenPipelineState(const RuntimeMaterialResource &material,
	                                                           bool decal = false, bool hdrTarget = false);
	/// <summary>
	/// モデル単体の深度を読む画面処理のPSOを初回だけ作り、以降はCacheから返す。
	/// </summary>
	/// <param name="material">画面処理のMaterial</param>
	/// <param name="target">描画先の形</param>
	/// <returns>Cacheが所有するPSO</returns>
	ID3D12PipelineState *ResolveModelScreenPipelineState(const RuntimeMaterialResource &material,
	                                                     const RenderTargetLayout &target);
	/// <summary>
	/// 描画先の形・ステンシル・頂点シェーダーを変えたModelのPSOを、鍵ごとに初回だけ作る。
	/// </summary>
	/// <param name="material">描くMaterial</param>
	/// <param name="useSkinning">Skinningする場合はtrue</param>
	/// <param name="useInstancing">Instancingする場合はtrue</param>
	/// <param name="blendMode">合成方法</param>
	/// <param name="vertexShaderPath">差し替える頂点シェーダー。空なら標準</param>
	/// <returns>Cacheが所有するPSO</returns>
	ID3D12PipelineState *ResolveModelVariantPipelineState(const Material &material, bool useSkinning, bool useInstancing,
	                                                      BlendMode blendMode, const std::filesystem::path &vertexShaderPath);
	/// <summary>
	/// 体の深度だけを書くPSOを初回だけ作り、以降はCacheから返す。
	/// </summary>
	/// <param name="useSkinning">Skinningする場合はtrue</param>
	/// <returns>Cacheが所有するPSO</returns>
	ID3D12PipelineState *ResolveIsolatedDepthPipelineState(bool useSkinning);
	/// <summary>
	/// 並べた半透明の項目から同じModel・同じパスの続きを集め、体だけの深度を作ってから、その周りの画面へMaterialを掛ける。
	/// </summary>
	/// <param name="first">パスの最初の項目の位置</param>
	/// <returns>パスの次の項目の位置</returns>
	size_t DrawModelScreenPass(size_t first);
	/// <summary>
	/// 体の骨の位置を画面へ映し、画面処理を掛ける範囲を求める。
	/// </summary>
	/// <param name="model">画面処理を掛けるModel</param>
	/// <param name="skinning">このFrameのBone行列</param>
	/// <param name="transform">ModelからClip空間までの変換</param>
	/// <returns>画面のPixelの範囲。求められなければ画面全体</returns>
	D3D12_RECT ScreenPassArea(const ModelInstance &model, const SkinningConstantBuffer &skinning,
	                       const DirectX::XMMATRIX &transform) const;
	/// <summary>
	/// Runtime Spriteを検索する。
	/// </summary>
	/// <param name="spriteId">対象SpriteのRuntime ID</param>
	/// <returns>検索したRuntime Spriteを返す。</returns>
	RuntimeSprite &FindRuntimeSprite(std::uint64_t spriteId);
	/// <summary>
	/// GPU Model再構築前にAnimation時刻などRuntime Playback状態を定義Mapへ退避する。
	/// </summary>
	void CaptureModelRuntimeState();
	/// <summary>
	/// Modelの一覧が変わっていれば、GPUの頂点・Texture・描画の一覧を作り直す。
	/// </summary>
	void RebuildModelResourcesIfNeeded();
	/// <summary>
	/// Back BufferのRender Target Viewを作る。
	/// </summary>
	void CreateRenderTargetViews();
	/// <summary>
	/// 場面を描くHDRの色の描画先を作る。
	/// </summary>
	void CreateSceneColorTexture();
	/// <summary>
	/// Bloomの抜き出し・横のぼかし・縦のぼかしの描画先を作る。
	/// </summary>
	void CreateBloomTextures();
	/// <summary>
	/// SceneColorと同じHDR FormatのFog合成先を作る。
	/// </summary>
	void CreateFogColorTexture();
	/// <summary>
	/// 画面と同じ大きさの描画先Textureを作り、RTVとSRVを決まった位置へ作る。
	/// </summary>
	/// <param name="target">作った描画先を受け取る組</param>
	/// <param name="rtvIndex">RTV Heapの中の位置</param>
	/// <param name="srvIndex">SRV Heapの中の位置</param>
	/// <param name="createResourceLabel">作成に失敗した時の診断名</param>
	/// <param name="format">Textureの形式</param>
	/// <param name="clearColor">最適化されたClearの色（RGBA）</param>
	void CreateScreenTarget(ScreenTarget &target, UINT rtvIndex, UINT srvIndex, const char *createResourceLabel,
	                        DXGI_FORMAT format, const std::array<float, 4> &clearColor = { 0.0f, 0.0f, 0.0f, 1.0f });
	/// <summary>
	/// 場面の深度Bufferと、Decalを受ける面の深度の写しを作る。
	/// </summary>
	void CreateDepthBuffer();
	/// <summary>
	/// Back BufferごとのCommand Allocatorと、描画のCommand List・転送の準備を作る。
	/// </summary>
	void CreateCommandObjects();
	/// <summary>
	/// GPUの完了を待つFenceを作る。
	/// </summary>
	void CreateFence();
	/// <summary>
	/// Shaderが読むTextureのViewのHeapを作る。
	/// </summary>
	void CreateTextureDescriptorHeap();
	/// <summary>
	/// 影の3段のMapと、それを読むViewを作る。
	/// </summary>
	void CreateShadowMap();
	/// <summary>
	/// 空いているTextureのDescriptorの番号を1つ確保する。
	/// </summary>
	/// <returns>確保したTexture Descriptor Indexを返す。</returns>
	UINT AllocateTextureDescriptorIndex();
	/// <summary>
	/// Textureの番号を空きへ戻す。既定の白・黒・平らな法線は戻さない。
	/// </summary>
	/// <param name="textureIndex">Textureの番号（SRV Heapの位置）</param>
	void ReleaseTextureDescriptorIndex(UINT textureIndex);
	/// <summary>
	/// GPUを待った後に、どこからも使われていないPathのTextureを捨てる。
	/// </summary>
	void CollectUnusedPathTexturesAfterGpuWait();
	/// <summary>
	/// PathのTextureを作る。同じPathは作り直さず同じ番号を返す。
	/// </summary>
	/// <param name="path">画像のPath</param>
	/// <returns>作ったTextureの番号</returns>
	UINT CreateTextureFromFile(const std::filesystem::path &path);
	/// <summary>
	/// Textureの無いMaterialが使う1画素の白を作る。
	/// </summary>
	/// <returns>白い1画素のTextureの番号</returns>
	UINT CreateWhiteTexture();
	/// <summary>
	/// 発光の無いMaterialが使う1画素の黒を作る。
	/// </summary>
	/// <returns>黒い1画素のTextureの番号</returns>
	UINT CreateBlackTexture();
	/// <summary>
	/// 法線Mapの無いMaterialが使う平らな法線の1画素を作る。
	/// </summary>
	/// <returns>平らな法線の1画素のTextureの番号</returns>
	UINT CreateFlatNormalTexture();
	/// <summary>
	/// 復号済みの画像（RGBA8）からGPUのTextureを作る。File経由と同じ準備・記録の手順を使う。
	/// </summary>
	/// <param name="image">GPU Upload対象のDecode済みImage</param>
	/// <returns>登録したTextureのDescriptor Index</returns>
	UINT CreateTextureFromImage(const ImageData &image);
	/// <summary>
	/// 復号済みの画像（RGBA8）からGPUのTextureだけを作る。Descriptorへは登録せず、所有は呼出し側へ渡す。
	/// </summary>
	/// <param name="image">GPU Upload対象のDecode済みImage</param>
	/// <returns>作ったTexture</returns>
	ComPtr<ID3D12Resource> CreateStandaloneTexture(const ImageData &image);
	/// <summary>
	/// Texture Uploadを事前準備する。
	/// </summary>
	/// <param name="width">対象の横幅</param>
	/// <param name="height">対象の縦幅</param>
	/// <returns>準備したTexture Uploadを返す。</returns>
	PreparedTextureUpload PrepareTextureUpload(UINT width, UINT height);
	/// <summary>
	/// Prepared Texture UploadのMapped BufferをUnmapしてCPU Pointerを無効化する。
	/// </summary>
	/// <param name="preparedUpload">GPU Copyに必要なUpload Resourceと最終State</param>
	void UnmapPreparedTextureUpload(PreparedTextureUpload &preparedUpload);
	/// <summary>
	/// Prepared Image DataからTexture ResourceとCopy CommandをUpload Contextへ記録する。
	/// </summary>
	/// <param name="preparedUpload">GPU Copyに必要なUpload Resourceと最終State</param>
	/// <returns>登録したTextureのDescriptor Indexを返す。</returns>
	UINT RecordPreparedTextureUpload(PreparedTextureUpload &&preparedUpload);
	/// <summary>
	/// Modelを描く準備として、Shaderを読み、Root Signatureと全Pipeline Stateを作り、描画範囲を画面全体にする。
	/// </summary>
	void CreateMeshPipeline();
	/// <summary>
	/// ビルド時に作ったBuiltin ShaderのCSOをPackから読む。
	/// </summary>
	void LoadBuiltinShaders();
	/// <summary>
	/// Modelの描画に使うRoot Signatureを作る。
	/// </summary>
	void CreateModelRootSignature();
	/// <summary>
	/// Pipeline Stateの管理へ渡す、Root Signature・Shader・Formatの設定を作る。頂点の入力は呼出し側で設定する。
	/// </summary>
	/// <returns>頂点の入力以外を設定した値</returns>
	PipelineStateManager::BuildSettings CreatePipelineBuildSettings() const;
	/// <summary>
	/// ViewportとScissorを、Clientの大きさの全体へ合わせる。
	/// </summary>
	void ResetViewportToClient();
	/// <summary>
	/// TextureのPathごとにGPUのTextureを用意し、cacheへ番号を書き込む。生成済みや準備済みのTextureは共有する。
	/// </summary>
	/// <param name="texturePaths">ModelのMaterialが使うTextureのPath一覧</param>
	/// <param name="textureCache">共有GPU Texture Cache</param>
	void CreateModelTextureCache(const std::vector<std::filesystem::path> &texturePaths,
	                             std::unordered_map<std::wstring, UINT> &textureCache);
	/// <summary>
	/// 生成済みのTextureや準備済みの画像があるPathを、cacheへ登録する。
	/// </summary>
	/// <param name="texturePaths">TextureのPath</param>
	/// <param name="textureCache">番号を書き込む先</param>
	/// <returns>まだ読み込みと転送が必要なPath</returns>
	std::vector<std::filesystem::path> ShareExistingTextures(const std::vector<std::filesystem::path> &texturePaths,
	                                                         std::unordered_map<std::wstring, UINT> &textureCache);
	/// <summary>
	/// 1回分のTextureを読み込んでGPUへ転送する。
	/// </summary>
	/// <param name="texturePaths">今回読み込むTextureのPath</param>
	/// <param name="textureCache">番号を書き込む先</param>
	void UploadTextureBatch(std::span<const std::filesystem::path> texturePaths,
	                        std::unordered_map<std::wstring, UINT> &textureCache);
	/// <summary>
	/// Model設定のMaterialの上書きで使うTextureのPathを、重複なく集める。
	/// </summary>
	/// <param name="modelSettings">Materialの上書きを持つModelの設定</param>
	/// <returns>収集したOverride Texture Pathsを返す。</returns>
	std::vector<std::filesystem::path> CollectOverrideTexturePaths(
	    const std::vector<ModelLoadSettings> &modelSettings);
	/// <summary>
	/// Modelの定義から、頂点・Index・Morphの共有Buffer、Material、Sub Mesh、描画する個体を作り直す。
	/// </summary>
	/// <param name="runtimeDefinitions">Runtime Model IDごとの状態定義Map</param>
	void CreateMeshBuffers(const std::vector<RuntimeModelDefinition> &runtimeDefinitions);
	/// <summary>
	/// 1つのModelを読む。Worker Threadで準備済みならその写しを使う。別Threadから呼んでよい。
	/// </summary>
	/// <param name="setting">読むModelの設定</param>
	/// <returns>読み込み結果</returns>
	MeshData ImportModel(const ModelLoadSettings &setting) const;
	/// <summary>
	/// 同じFileのModelを一度だけ、別Threadで並列に読む。読み込みの間に、設定Fileで決まるTextureを先に準備する。
	/// </summary>
	/// <param name="modelSettings">読み込むModelの設定</param>
	/// <param name="textureCache">先に準備したTextureを書き込む先</param>
	/// <returns>Fileの識別名ごとの読み込み結果</returns>
	std::unordered_map<std::string, MeshData> ImportModels(const std::vector<ModelLoadSettings> &modelSettings,
	                                                       std::unordered_map<std::wstring, UINT> &textureCache);
	/// <summary>
	/// Textureの無いMaterialに使う白・黒・平らな法線のTextureを、まだ無ければ作る。
	/// </summary>
	void EnsureFallbackTextures();
	/// <summary>
	/// 全Modelの合計数から共有の頂点・Index・Morphの領域を確保し、MaterialとSub Meshの一覧を空にする。
	/// </summary>
	/// <param name="importedModels">読み込んだModel</param>
	/// <returns>領域を確保した、空の共有の頂点・Index・Morph</returns>
	MeshGeometry ReserveMeshGeometry(const std::unordered_map<std::string, MeshData> &importedModels);
	/// <summary>
	/// 読み込んだModelと実行時のMaterialが使うTextureのPathを、重複を除いて集める。
	/// </summary>
	/// <param name="modelSettings">描画するModelの設定</param>
	/// <param name="importedModels">読み込んだModel</param>
	/// <returns>読み込む順のTextureのPath</returns>
	std::vector<std::filesystem::path> CollectModelTexturePaths(
	    const std::vector<ModelLoadSettings> &modelSettings,
	    const std::unordered_map<std::string, MeshData> &importedModels) const;
	/// <summary>
	/// TextureのPathから準備済みのTextureの番号を返す。Pathが空ならfallbackを返す。
	/// </summary>
	/// <param name="textureCache">準備済みのTexture</param>
	/// <param name="texturePath">MaterialのTextureのPath</param>
	/// <param name="fallbackTextureIndex">Pathが空の時の番号</param>
	/// <returns>描画に使うTextureの番号</returns>
	static UINT ResolveModelTexture(const std::unordered_map<std::wstring, UINT> &textureCache,
	                                const std::filesystem::path &texturePath, UINT fallbackTextureIndex);
	/// <summary>
	/// MaterialのTextureの番号を決める。無いTextureは白・黒・平らな法線で補う。
	/// </summary>
	/// <param name="material">番号を書き込むMaterial</param>
	/// <param name="textureCache">準備済みのTexture</param>
	void AssignMaterialTextures(Material &material, const std::unordered_map<std::wstring, UINT> &textureCache) const;
	/// <summary>
	/// 物理の形が、描画する標準形状と合っているかを確かめる。
	/// </summary>
	/// <param name="setting">確かめるModelの設定</param>
	static void ValidateModelPhysics(const ModelLoadSettings &setting);
	/// <summary>
	/// 1つのModelの頂点・Index・Morphを共有の領域の末尾へ足し、MaterialとSub Meshを全体の一覧へ追加する。
	/// </summary>
	/// <param name="setting">Modelの設定</param>
	/// <param name="meshData">読み込んだModel。所有を受け取る</param>
	/// <param name="textureCache">準備済みのTexture</param>
	/// <param name="geometry">追加する先の共有の領域</param>
	/// <returns>個体が参照するSub Mesh・Material・Bone・Animationの範囲</returns>
	LoadedModelInfo AppendModelGeometry(const ModelLoadSettings &setting, MeshData &&meshData,
	                                    const std::unordered_map<std::wstring, UINT> &textureCache, MeshGeometry &geometry);
	/// <summary>
	/// 設定と共有の範囲から描画する個体を作り、実行時の状態があれば引き継ぐ。
	/// </summary>
	/// <param name="setting">Modelの設定</param>
	/// <param name="loadedModel">共有の範囲</param>
	/// <param name="runtimeDefinition">実行時の状態。無ければnullptr</param>
	/// <returns>描画する個体</returns>
	ModelInstance CreateModelInstance(const ModelLoadSettings &setting, const LoadedModelInfo &loadedModel,
	                                  const RuntimeModelDefinition *runtimeDefinition);
	/// <summary>
	/// swayResetAnimationsの名前が、Modelに収録されたAnimationにあるかを確かめる。
	/// </summary>
	/// <param name="model">確かめる個体</param>
	static void ValidateSwayResetAnimations(const ModelInstance &model);
	/// <summary>
	/// 共有の頂点・Index・MorphをGPUの静的Bufferへ送り、描画に使うViewを作る。
	/// </summary>
	/// <param name="geometry">送る頂点・Index・Morph。所有を受け取る</param>
	void UploadMeshGeometry(MeshGeometry &&geometry);
	/// <summary>
	/// 全ModelのMorphの差分を、Shaderが読むBufferへ送る。
	/// </summary>
	/// <param name="morphVertexDeltas">Morph Targetごとの頂点Position差分</param>
	void CreateMorphTargetBuffer(std::vector<MorphVertexDelta> morphVertexDeltas);
	/// <summary>
	/// Sub Meshを、影・不透明・半透明の描く一覧へ振り分ける。
	/// </summary>
	void CreateDrawItemLists();
	/// <summary>
	/// 非表示でも固定Bufferへ残せる非変形の不透明個体かを判定する。
	/// </summary>
	/// <param name="model">生成対象の個体</param>
	/// <param name="bounds">Import済みの固定境界</param>
	/// <returns>可視範囲だけで表示を切り替えられる場合はtrue</returns>
	bool CanRetainDisabledInstance(const ModelInstance &model, const VisibilityBounds &bounds) const;
	/// <summary>
	/// Modelを、同じModel・Material・描き方の群へ加える。無ければ群を作る。
	/// </summary>
	/// <param name="setting">適用対象1件の設定値</param>
	/// <param name="model">群へ加えるModel</param>
	/// <param name="bounds">Import後のMesh境界</param>
	void AddInstancedModelInstance(const ModelLoadSettings &setting, const ModelInstance &model,
	                               const VisibilityBounds &bounds);
	/// <summary>
	/// 全Instancingの群の、個体の行列のBufferを作る。
	/// </summary>
	void CreateInstanceBuffers();
	/// <summary>
	/// 1つの群の、個体の行列のBufferを作る。
	/// </summary>
	/// <param name="group">同一描画条件でまとめたModel Instance Group</param>
	void CreateInstanceBuffer(InstancedModelGroup &group);
	/// <summary>
	/// 描画するModelとInstancingの群ごとに、Back Bufferの数だけ定数Bufferを作って開いたままにする。
	/// </summary>
	void CreateConstantBuffer();
	/// <summary>
	/// CPUから毎Frame書き込むBufferを、Back Bufferの数だけUpload Heapへ作り、開いた先を記録する。
	/// </summary>
	/// <param name="size">1つのBufferのバイト数</param>
	/// <param name="buffers">作ったBufferの書き込み先</param>
	/// <param name="mappedData">開いた先の書き込み先</param>
	/// <param name="label">失敗時のMessageに使う名前</param>
	void CreateMappedUploadBuffers(UINT size, std::vector<ComPtr<ID3D12Resource>> &buffers,
	                               std::vector<uint8_t *> &mappedData, const std::string &label);
	/// <summary>
	/// Back Bufferごとの、粒の頂点と定数のBufferを作る。
	/// </summary>
	void CreateParticleBuffers();
	/// <summary>
	/// 1Frameに書ける粒の頂点の数を返す。
	/// </summary>
	/// <returns>粒の頂点の数</returns>
	UINT ParticleVertexCapacity() const;
	/// <summary>
	/// 粒と物理のDebug線を合わせて、頂点Bufferへ書ける頂点の数を返す。
	/// </summary>
	/// <returns>頂点Bufferの頂点の数</returns>
	UINT ParticleVertexBufferCapacity() const;
	/// <summary>
	/// 内容が変わらないBufferをGPUへ送り、指定の状態にする。
	/// </summary>
	/// <param name="sourceData">Audio Sourceへ適用する再生Data</param>
	/// <param name="bufferSize">bufferのSize</param>
	/// <param name="finalState">Upload完了後のD3D12 Resource State</param>
	/// <param name="destinationBuffer">Copy先Buffer Resource</param>
	/// <param name="debugName">対象を識別するdebug名</param>
	void CreateStaticBuffer(const void *sourceData, UINT bufferSize, D3D12_RESOURCE_STATES finalState,
	                        ComPtr<ID3D12Resource> &destinationBuffer, const char *debugName);
	/// <summary>
	/// CameraのView行列を作る。
	/// </summary>
	/// <returns>Cameraの視点の行列</returns>
	DirectX::XMMATRIX CreateViewMatrix() const;
	/// <summary>
	/// Cameraの画角と描画領域の縦横比から投影行列を作る。
	/// </summary>
	/// <returns>透視投影の行列</returns>
	DirectX::XMMATRIX CreateProjectionMatrix() const;
	/// <summary>
	/// SpriteとTextを、画面の上に描く頂点へ組み立てる。
	/// </summary>
	void BuildScreenUi();
	/// <summary>
	/// 粒の頂点を、今のBack BufferのBufferへ書く。
	/// </summary>
	void BuildParticleVertices();
	/// <summary>
	/// 物理のDebug線の頂点を、粒の頂点の後ろへ書く。
	/// </summary>
	void BuildPhysicsDebugVertices();
	/// <summary>
	/// 粒のTextureのPathから、TextureのDescriptorの番号を引く。初めてのPathなら読み込む。
	/// </summary>
	/// <param name="textureName">粒のTextureのPath</param>
	/// <returns>解決したParticle Texture Indexを返す。</returns>
	UINT ResolveParticleTextureIndex(const std::string &textureName);
	/// <summary>
	/// このFrameのCameraと影の投影を決め、描画する全Model・Instancingの群・Particleの定数Bufferへ書き込む。
	/// </summary>
	void UpdateConstantBuffer();
	/// <summary>
	/// 1つの物を描くための場面の定数（変換・光源・影・法線Mapの有無）を作る。
	/// </summary>
	/// <param name="world">物のWorld行列</param>
	/// <param name="view">CameraのView行列</param>
	/// <param name="projection">Cameraの投影行列</param>
	/// <param name="eye">Cameraの位置。nullなら場面のCamera</param>
	/// <returns>定数Bufferへ書く値</returns>
	SceneConstantBuffer CreateSceneConstants(const DirectX::XMMATRIX &world, const DirectX::XMMATRIX &view,
	                                         const DirectX::XMMATRIX &projection,
	                                         const DirectX::XMFLOAT3 *eye = nullptr) const;
	/// <summary>
	/// 1つのModelの場面の定数と、Skinningする場合はBoneの行列を書き込む。
	/// </summary>
	/// <param name="model">書き込むModel</param>
	/// <param name="view">CameraのView行列</param>
	/// <param name="projection">Cameraの投影行列</param>
	void UpdateModelConstants(ModelInstance &model, const DirectX::XMMATRIX &view, const DirectX::XMMATRIX &projection);
	/// <summary>
	/// Instancingの群の見える個体を選び直し、群の定数・Boneの行列・個体の並びを書き込む。
	/// </summary>
	/// <param name="group">書き込む群</param>
	/// <param name="view">CameraのView行列</param>
	/// <param name="projection">Cameraの投影行列</param>
	void UpdateInstancedGroupConstants(InstancedModelGroup &group, const DirectX::XMMATRIX &view,
	                                   const DirectX::XMMATRIX &projection);
	/// <summary>
	/// 半透明を重ねて描けるよう、群の個体をCameraから遠い順に並べ直す。
	/// </summary>
	/// <param name="group">並べ直す群</param>
	void SortInstancesBackToFront(InstancedModelGroup &group) const;
	/// <summary>
	/// Particleの定数（CameraのView投影）を書き込む。
	/// </summary>
	/// <param name="view">CameraのView行列</param>
	/// <param name="projection">Cameraの投影行列</param>
	void UpdateParticleConstants(const DirectX::XMMATRIX &view, const DirectX::XMMATRIX &projection);
	/// <summary>
	/// Mapped Constant / Instance BufferをUnmapし、再生成可能な状態へ戻す。
	/// </summary>
	/// <param name="unmapParticleBuffers">Model再構築時にParticle用Mapped Bufferも解除する場合はtrue</param>
	void UnmapConstantBuffers(bool unmapParticleBuffers = true);
	/// <summary>
	/// For Gpuの完了を待つ。
	/// </summary>
	void WaitForGpu();
	/// <summary>
	/// Command QueueへFence Signalを発行し、今回のFence値を返す。
	/// </summary>
	/// <returns>SignalしたFence値を返す。</returns>
	uint64_t Signal();
	/// <summary>
	/// For Frameの完了を待つ。
	/// </summary>
	/// <param name="frameContext">現在FrameのCommand AllocatorとFence状態</param>
	void WaitForFrame(const FrameContext &frameContext);
	/// <summary>
	/// Message処理とDevice切断の確認を続けながらFence完了を待つ。
	/// </summary>
	/// <param name="fenceValue">GPU完了待ちの対象Fence値</param>
	void WaitForFenceValue(uint64_t fenceValue);

	// Rendererより長く生存し、GPU待ち中のWindow Messageを処理する管理元を保持する。
	WindowSystem *m_windowSystem = nullptr;
	// Factory・Device・Queueと、Tearingの対応。最初に宣言し、他のGPU資源より後に解放する。
	GraphicsDevice m_graphics;
	// 画面へ出すBack Bufferの組。
	ComPtr<IDXGISwapChain3> m_swapChain;
	// Back Bufferと描画先TextureのRender Target ViewのHeap。
	ComPtr<ID3D12DescriptorHeap> m_rtvHeap;
	// 深度BufferのDepth Stencil ViewのHeap。
	ComPtr<ID3D12DescriptorHeap> m_dsvHeap;
	// Shaderが読むTextureのViewのHeap。Shaderから見える。
	ComPtr<ID3D12DescriptorHeap> m_srvHeap;
	// Swap ChainのBack Buffer。
	std::array<ComPtr<ID3D12Resource>, MaximumFrameBufferCount> m_renderTargets;
	// Back BufferごとのCommand AllocatorとFenceの値。
	std::array<FrameContext, MaximumFrameBufferCount> m_frameContexts;
	// 場面の深度Buffer。
	ComPtr<ID3D12Resource> m_depthBuffer;
	// 段ごとの、それまでに描いた不透明面の深度（レイヤーの深度）を保持する。
	std::array<ComPtr<ID3D12Resource>, MaxLayerDepths> m_layerDepths;
	// 画面処理で使う体だけの深度を保持する。
	ComPtr<ID3D12Resource> m_isolatedDepth;
	// 体だけの深度を読むViewのGPU側の位置を保持する。
	D3D12_GPU_DESCRIPTOR_HANDLE m_isolatedDepthSrvGpuHandle{};
	// 画面処理のPSOを、ShaderのPathと出力先ごとに保持する。
	std::unordered_map<std::string, ComPtr<ID3D12PipelineState>> m_modelScreenPipelineStates;
	// 体の深度だけを書くPSOを、Skinningの有無ごとに保持する。
	std::array<ComPtr<ID3D12PipelineState>, 2> m_isolatedDepthPipelineStates;
	// 段0のレイヤーの深度のSRVを保持する。段kはその後ろへ続く。
	D3D12_GPU_DESCRIPTOR_HANDLE m_layerDepthSrvGpuHandle{};
	// ゲーム側から受け取った描画パイプラインのパスの並びを保持する。
	RenderPassSequence m_renderPasses;
	// 段ごとのレイヤー（ビットの組）を保持する。パスの並びから決まる。
	std::array<std::uint32_t, MaxLayerDepths> m_layerDepthMasks{};
	// 使うレイヤーの深度のSlotの数を保持する。パスの並びから決まる。
	std::uint32_t m_layerDepthCount = 0;
	// 環境描画の設定とPSOを保持する。
	EnvironmentRenderer m_environment;
	// 投影箱の一覧と共有描画PSOを保持する。
	DecalRenderer m_decals;
	// Drawごとに固定し、FrameのFenceに従って再利用するMaterial定数を保持する。
	MaterialConstantArena m_materialConstants;
	// Cameraの移動に依存しないSkybox Textureの共有Indexを保持する。
	UINT m_skyboxTextureIndex = InvalidTextureIndex;
	// Model再構築でもSkybox Textureを生存させる参照Keyを保持する。
	std::wstring m_skyboxTextureCacheKey;
	// Fogが参照するScene DepthのSRVを保持する。
	D3D12_GPU_DESCRIPTOR_HANDLE m_sceneDepthSrvGpuHandle{};
	// 場面を描くHDRの色。
	ScreenTarget m_sceneColor;
	// HDRの発光を保ったまま霧を重ねる合成先。
	ScreenTarget m_fogColor;
	// Bloomで明るい所だけを抜き出した描画先。
	ScreenTarget m_bloomExtract;
	// Bloomの横方向のぼかし。
	ScreenTarget m_bloomHorizontalBlur;
	// Bloomの縦方向のぼかし。
	ScreenTarget m_bloomVerticalBlur;
	// 1Frameの描画を記録するCommand List。
	ComPtr<ID3D12GraphicsCommandList> m_commandList;
	// Modelの描画のRoot Signature。
	ComPtr<ID3D12RootSignature> m_rootSignature;
	// Modelの描画・影・全画面効果・粒のPipeline State。
	PipelineStateManager m_pipelineStateManager;
	// 全Modelで共有する頂点Buffer。
	ComPtr<ID3D12Resource> m_vertexBuffer;
	// 全Modelで共有するIndex Buffer。
	ComPtr<ID3D12Resource> m_indexBuffer;
	// 全ModelのMorphの差分を並べたBuffer。
	ComPtr<ID3D12Resource> m_morphTargetBuffer;
	// Back Bufferごとの、粒とDebug線の頂点Buffer。
	std::array<ComPtr<ID3D12Resource>, MaximumFrameBufferCount> m_particleVertexBuffers;
	// Back Bufferごとの、粒の定数Buffer。
	std::array<ComPtr<ID3D12Resource>, MaximumFrameBufferCount> m_particleConstantBuffers;
	// 距離別の影Texture・深度Viewを保持する。
	CascadedShadowMap m_cascadedShadowMap;
	// 当Frameで固定配置の影をCacheから合成するかを保持する。
	bool m_staticShadowActive = false;
	// 今Frameで共用する影の投影とGPU定数を保持する。
	DirectionalShadowFrame m_shadowFrame{};
	// 現在描く影の距離段を保持する。
	UINT m_shadowCascadeIndex = 0;
	// 通常の頂点ShaderのCSO。
	std::vector<uint8_t> m_vertexShader;
	// Instancingの頂点ShaderのCSO。
	std::vector<uint8_t> m_instancedVertexShader;
	// Skinningの頂点ShaderのCSO。
	std::vector<uint8_t> m_skinnedVertexShader;
	// SkinningとInstancingの頂点ShaderのCSO。
	std::vector<uint8_t> m_skinnedInstancedVertexShader;
	// 影の頂点ShaderのCSO。
	std::vector<uint8_t> m_shadowVertexShader;
	// Alpha切り抜きも扱うDepth専用Pixel Shaderを保持する。
	std::vector<uint8_t> m_shadowPixelShader;
	// Instancingの影の頂点ShaderのCSO。
	std::vector<uint8_t> m_instancedShadowVertexShader;
	// Skinningの影の頂点ShaderのCSO。
	std::vector<uint8_t> m_skinnedShadowVertexShader;
	// SkinningとInstancingの影の頂点ShaderのCSO。
	std::vector<uint8_t> m_skinnedInstancedShadowVertexShader;
	// 全画面の三角形の頂点ShaderのCSO。
	std::vector<uint8_t> m_fullscreenVertexShader;
	// 標準の照明のPixel ShaderのCSO。
	std::vector<uint8_t> m_phongPixelShader;
	// 法線を色で見るDebugのPixel ShaderのCSO。
	std::vector<uint8_t> m_normalPixelShader;
	// 画面へ写すPixel ShaderのCSO。
	std::vector<uint8_t> m_fullscreenPixelShader;
	// 粒の頂点ShaderのCSO。
	std::vector<uint8_t> m_particleVertexShader;
	// 粒のPixel ShaderのCSO。
	std::vector<uint8_t> m_particlePixelShader;
	// Bloomの抜き出しのPixel ShaderのCSO。
	std::vector<uint8_t> m_bloomExtractPixelShader;
	// BloomのぼかしのPixel ShaderのCSO。
	std::vector<uint8_t> m_bloomBlurPixelShader;
	// Bloomの合成のPixel ShaderのCSO。
	std::vector<uint8_t> m_bloomCompositePixelShader;
	// 共有の頂点BufferのView。
	D3D12_VERTEX_BUFFER_VIEW m_vertexBufferView{};
	// Back Bufferごとの、粒の頂点BufferのView。
	std::array<D3D12_VERTEX_BUFFER_VIEW, MaximumFrameBufferCount> m_particleVertexBufferViews{};
	// 共有のIndex BufferのView。
	D3D12_INDEX_BUFFER_VIEW m_indexBufferView{};
	// 共有のIndexの数。
	UINT m_indexCount = 0;
	// 今のFrameに書いた粒とDebug線の頂点の数。
	UINT m_particleVertexCount = 0;
	// 物理のDebug線の、粒の頂点Bufferの中での最初の位置。
	UINT m_physicsDebugStartVertex = 0;
	// 物理のDebug線の頂点の数。表示していなければ0。
	UINT m_physicsDebugVertexCount = 0;
	// 自前Particleの頂点の組み立てと、描画のまとまりを保持する。
	ParticleVertexBuilder m_particleVertices;
	// 物理のDebug表示の線の組み立てを保持する。
	PhysicsDebugLineBuilder m_physicsDebugLines;
	// 描画先の形・ステンシル・頂点シェーダーを変えたPipeline Stateを、鍵の文字列ごとに保持する。
	std::unordered_map<std::string, ComPtr<ID3D12PipelineState>> m_variantPipelineStates;
	// 読んだShaderのバイト列を、Pathごとに保持する。
	std::unordered_map<std::string, std::vector<std::uint8_t>> m_shaderBytecode;
	// Custom ShaderのPathごとの、ModelのPipeline State。
	std::unordered_map<std::string, ComPtr<ID3D12PipelineState>> m_customModelPipelineStates;
	// Materialの影用Custom Pixel ShaderのPSOをPath・Skinning・Instancingごとに保持する。
	std::unordered_map<std::string, ComPtr<ID3D12PipelineState>> m_customShadowPipelineStates;
	// Custom ShaderのPathごとの、全画面効果のPipeline State。
	std::unordered_map<std::string, ComPtr<ID3D12PipelineState>> m_customFullscreenPipelineStates;
	// 画面全体へ描くViewport。
	D3D12_VIEWPORT m_viewport{};
	// 画面全体へ描くScissor。
	D3D12_RECT m_scissorRect{};
	// 影のMapを読むView。
	D3D12_GPU_DESCRIPTOR_HANDLE m_shadowMapSrvGpuHandle{};
	// Morphの差分のBufferを読むView。
	D3D12_GPU_DESCRIPTOR_HANDLE m_morphTargetSrvGpuHandle{};
	// SRV Heapの番号ごとのTextureと、空き番号・Pathとの対応。
	TextureSlots m_textureSlots;
	// 現在のModel / Runtime Materialが参照するTexture Cache Keyを保持する。
	std::unordered_set<std::wstring> m_modelTextureCacheKeys;
	// Base / Specular Texture未指定時に使う1x1 White Texture Indexを保持する。
	UINT m_whiteTextureIndex = InvalidTextureIndex;
	// Emission未指定時に使う1x1 Black Texture Indexを保持する。
	UINT m_blackTextureIndex = InvalidTextureIndex;
	// Normal Map未指定時に使うFlat Normal Texture Indexを保持する。
	UINT m_flatNormalTextureIndex = InvalidTextureIndex;
	// Particle JSONから参照したTextureの共有Cache KeyとDescriptor Indexを保持する。
	std::unordered_map<std::wstring, UINT> m_particleTextureIndices;
	// 全ModelのMaterial。Sub MeshのmaterialIndexの順。
	std::vector<Material> m_materials;
	// 全ModelのSub Mesh。
	std::vector<SubMesh> m_subMeshes;
	// Instancingしない描画中のModelの個体。
	std::vector<ModelInstance> m_modelInstances;
	// 同じModelをまとめて描くInstancingの群。
	std::vector<InstancedModelGroup> m_instancedModelGroups;
	// C APIから作ったModelの定義と状態。再構築しても残る。
	std::vector<RuntimeModelDefinition> m_runtimeModelDefinitions;
	// C APIから作った実行時Material。
	std::vector<RuntimeMaterialResource> m_runtimeMaterials;
	// C APIから作ったSprite。
	std::vector<RuntimeSprite> m_runtimeSprites;
	// 影を描くModelのSub Mesh。
	std::vector<ModelSubMeshDrawItem> m_shadowModelDrawItems;
	// 不透明のModelのSub Mesh。
	std::vector<ModelSubMeshDrawItem> m_opaqueModelDrawItems;
	// 半透明と加算のModelのSub Mesh。
	std::vector<ModelSubMeshDrawItem> m_nonOpaqueModelDrawItems;
	// 今描く層と順番の、半透明のModelを奥から並べた一覧。毎回使い回す。
	std::vector<ModelSubMeshDrawItem> m_sortedNonOpaqueItems;
	// 影を描くInstancingの群のSub Mesh。
	std::vector<InstancedSubMeshDrawItem> m_shadowInstancedDrawItems;
	// 不透明のInstancingの群のSub Mesh。
	std::vector<InstancedSubMeshDrawItem> m_opaqueInstancedDrawItems;
	// 半透明と加算のInstancingの群のSub Mesh。
	std::vector<InstancedSubMeshDrawItem> m_nonOpaqueInstancedDrawItems;
	// Back Bufferごとの、粒の定数BufferのCPUから書き込む先。
	std::array<uint8_t *, MaximumFrameBufferCount> m_particleConstantBufferMappedData{};
	// Back Bufferごとの、粒の頂点BufferのCPUから書き込む先。
	std::array<ParticleVertex *, MaximumFrameBufferCount> m_particleVertexMappedData{};
	// 今のFrameのCamera。
	Camera m_camera;
	// Worker Threadで準備したModelと画像を借りて保持する。CoreRuntimeが所有する。
	PreparedAssetCache *m_preparedAssets = nullptr;
	// 揺れ物とDebug線に使う物理世界を借りて保持する。CoreRuntimeが所有する。
	PhysicsSystem *m_physicsSystem = nullptr;
	// ModelのBodyとSwayの生成・更新・解除を所有する。
	ModelPhysics m_modelPhysics;
	// FontとTextのCPU状態・参照関係を所有する。
	TextResourceStore m_textResources;
	// GPU完了のFenceと待機Eventを所有する。
	GpuFence m_gpuFence;
	// Texture / Meshの転送を保持する。
	ResourceUploader m_uploader;
	// 描く粒を借りて保持する。CoreRuntimeが所有する。
	const ParticleEffectManager *m_particleEffectManager = nullptr;
	// Effekseer Effectの再生管理と描画を保持する。
	EffekseerSystem m_effekseer;
	// 平行光とPoint / Spot Light。
	SceneLightManager m_sceneLightManager;
	// 画面の上に描くSpriteと文字。
	SpriteRenderer m_spriteRenderer;
	// Debug表示（Dear ImGui）。
	DebugUi m_debugUi;
	// 起動の段階ごとの時間。Debug表示に使う。
	std::vector<StartupTiming> m_startupTimings;
	// Render Target Viewの1つの大きさ（バイト）。
	UINT m_rtvDescriptorSize = 0;
	// Shaderが読むViewの1つの大きさ（バイト）。
	UINT m_srvDescriptorSize = 0;
	// 今描いているBack Bufferの番号。
	UINT m_frameIndex = 0;
	// 外から始めたFrameのFrame Context。外から始めていなければnullptr。
	FrameContext *m_externalFrameContext = nullptr;
	// 起動にかかった時間（ms）。
	float m_startupTimeMilliseconds = 0.0f;
	// Modelの読み込みで一番長くかかった時間（ms）。
	float m_modelImportTimeMilliseconds = 0.0f;
	// Textureの復号にかかった時間の合計（ms）。
	float m_textureDecodeTimeMilliseconds = 0.0f;
	// TextureのGPU資源の準備にかかった時間の合計（ms）。
	float m_textureResourceTimeMilliseconds = 0.0f;
	// 場面を描く前に塗る背景の色（RGBA）。
	std::array<float, 4> m_clearColor{};
	// Bloomで光らせ始める明るさ。
	float m_bloomThreshold = 0.0f;
	// Bloomの光らせ始めをなだらかにする幅。
	float m_bloomKnee = 0.0f;
	// Bloomを足す強さ。
	float m_bloomStrength = 0.0f;
	// Bloomのぼかしの広がりの倍率。
	float m_bloomBlurScale = 0.0f;
	// 影の投影で、注視点から光源側へ引く距離（m）。
	float m_shadowCameraDistance = 0.0f;
	// 影の投影の最小の幅（m）。
	float m_shadowCameraSize = 0.0f;
	// 影の投影の手前の距離（m）。
	float m_shadowCameraNearZ = 0.0f;
	// 影の投影の奥の距離（m）。
	float m_shadowCameraFarZ = 0.0f;
	// 実際のCameraから影を受ける視錐台の奥行きを保持する。
	float m_shadowViewDistance = 0.0f;
	// 近景の終了距離を保持する。
	float m_shadowNearSplit = 0.0f;
	// 中景の終了距離を保持する。
	float m_shadowMiddleSplit = 0.0f;
	// 各段末尾の補間割合を保持する。
	float m_shadowBlendFraction = 0.0f;
	// 平行光の影の濃さ（0から1）。
	float m_directionalShadowStrength = 0.9f;
	// 影のパスで影を落とすModelのレイヤー（Instancingの配置は含めない）。
	std::uint32_t m_shadowLayers = 0xFFFFFFFFu;
	// このFrameにBloomのパスでぼかしを作ったかを保持する。合成はこれが真の時だけBloomを重ねる。
	bool m_bloomDrawn = false;
	// ゲーム側が作った描画先を保持する。
	std::vector<RenderTextureResource> m_renderTextures;
	// 次に作る描画先へ渡す実行時ID。
	std::uint64_t m_nextRenderTextureId = 1;
	// 汎用の命令の今の描画先（targetsとdepthTarget）。全て0なら区間の既定。
	RenderPassCommand m_genericTarget;
	// 汎用の命令の描画先が区間の既定以外か。
	bool m_genericTargetActive = false;
	// 今結び付けている描画先の形とViewとViewport。
	BoundRenderTarget m_boundTarget;
	// DrawRenderersが差し替えて描くMaterial。差し替えていない間はnull。
	const RuntimeMaterialResource *m_overrideMaterial = nullptr;
	// DrawRenderersで場面以外から描くCamera。番号1が先頭。
	std::vector<Camera> m_renderCameras;
	// 場面以外のCameraで描いている間のView行列と投影行列と位置。描いていない間は空。
	std::optional<DrawCameraState> m_drawCamera;
	// 場面の区切りの間を実行中かを保持する。既定の描画先を場面の色とBack Bufferのどちらにするかに使う。
	bool m_scenePhase = false;
	// 標準の照明か、法線のDebug表示か。
	RenderMode m_renderMode = RenderMode::Phong;
	// 法線Mapを使うか。
	bool m_normalTextureEnabled = false;
	// 同じModelをまとめて描くInstancingを使うか。
	bool m_gpuInstancingEnabled = false;
	// 明るい所をにじませるBloomを掛けるか。
	bool m_bloomEnabled = false;
	// 粒の尾を描くか。
	bool m_particleTrailEnabled = false;
	// エンジンのデバッグ画面を表示するかを保持する。
	bool m_debugUiEnabled = false;
	// 物理の当たり判定などを描画するかを保持する。
	bool m_physicsDebugDrawEnabled = false;
	// 場面の表示（通常・法線・深度など）を保持する。
	CoreSceneView m_sceneView = CoreSceneView_Lit;
	// 垂直同期を待って表示するか。
	bool m_vsyncEnabled = false;
	// Mode切替後、解像度に関係なくSwapChainを再作成する要求を保持する。
	bool m_swapChainResizeRequired = false;
	// Modelの一覧が変わり、次のFrameの前にGPU資源を作り直す必要があるか。
	bool m_modelResourcesDirty = false;
	// 次に作るModel・Material・Spriteへ渡す実行時ID。
	std::uint64_t m_nextRuntimeResourceId = 1;
	// Windowの描画領域の幅（pixel）。
	UINT m_clientWidth = 0;
	// Windowの描画領域の高さ（pixel）。
	UINT m_clientHeight = 0;
	// Back Bufferの数。
	UINT m_frameBufferCount = 0;
	// 影のMapの1辺の大きさ（pixel）。
	UINT m_shadowMapSize = 0;
	// 読み込めるTextureの数を保持する。ViewのHeapはこれに予約分を足した大きさで作る。
	UINT m_textureCapacity = 256;
	// 1Frameに描けるSpriteと文字の数を保持する。
	UINT m_spriteCapacity = 4096;
	// 1Frameに描ける粒の数を保持する。粒の頂点Bufferの大きさを決める。
	UINT m_particleDrawCapacity = 4096;
	// 同時に再生できるEffekseerの効果のInstance数を保持する。
	UINT m_effekseerInstanceCapacity = 4000;

};
