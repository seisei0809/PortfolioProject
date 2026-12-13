#pragma once

#include "ModelTypes.h"
#include "SpriteRenderer.h"
#include "InstanceVisibility.h"
#include "ModelLoader.h"
#include "ParticleEffectSystem.h"
#include "PhysicsSystem.h"

// D3D12Rendererの内部で使う定数と、メンバの型になる補助構造体。描画の外からは使わない。

// Back Bufferの数の上限。Frameごとの資源の配列の大きさに使う。
constexpr UINT MaximumFrameBufferCount = 3;
// 交互に使う転送用Command Listの数。
constexpr UINT ResourceUploadContextCount = 2;
// Shaderが読むViewのHeapの末尾に予約する、描画先などのViewの数。読み込むTextureはその前の番号を使う。
constexpr UINT ReservedSrvCount = 13;
// 8K Textureを同時に展開しすぎないよう、CPU Decodeは2枚ずつ進める。
constexpr size_t ModelTextureDecodeBatchSize = 2;
// Morphの差分のBufferを読むViewのHeapの末尾からの位置。
constexpr UINT MorphTargetSrvSlot = 8;
// Scene DepthをFogから参照する予約Slotを保持する。
constexpr UINT SceneDepthSrvSlot = 9;
// HDR Fog出力のHeapの末尾からの位置。
constexpr UINT FogColorSrvSlot = 10;
// 場面の定数1つ分の、定数Buffer内の間隔（256バイト境界）。Modelのパスの定数をこの間隔で並べる。
constexpr UINT SceneConstantBufferStride = (sizeof(SceneConstantBuffer) + 255) & ~255u;
// 写せるレイヤーの深度の数。不透明面を段ごとに描き、各段の後の深度を写す。ShaderはT7から順に読む。
constexpr UINT MaxLayerDepths = 2;
// レイヤーの深度（各段の後の深度）の連続したSRVの先頭の、Heapの末尾からの位置。
constexpr UINT LayerDepthSrvSlot = 12;
// 画面処理で使う体だけの深度を読むViewのHeapの末尾からの位置。
constexpr UINT IsolatedDepthSrvSlot = 13;
// 場面の深度を読むView（読み取り専用の深度のDSVと一緒に使う）は持たない。7と6は空き。
// Bloomの抜き出しを読むViewのHeapの末尾からの位置。
constexpr UINT BloomExtractSrvSlot = 5;
// Bloomの横のぼかしを読むViewのHeapの末尾からの位置。
constexpr UINT BloomHorizontalBlurSrvSlot = 4;
// Bloomの縦のぼかしを読むViewのHeapの末尾からの位置。
constexpr UINT BloomVerticalBlurSrvSlot = 3;
// 場面の色を読むViewのHeapの末尾からの位置。
constexpr UINT SceneColorSrvSlot = 2;
// 影のMapを読むViewのHeapの末尾からの位置。
constexpr UINT ShadowMapSrvSlot = 1;
// 場面の色へのRender Target ViewのHeapの末尾からの位置。
constexpr UINT SceneColorRtvIndex = MaximumFrameBufferCount;
// Bloomの抜き出しへのRender Target ViewのHeapの末尾からの位置。
constexpr UINT BloomExtractRtvIndex = MaximumFrameBufferCount + 1;
// Bloomの横のぼかしへのRender Target ViewのHeapの末尾からの位置。
constexpr UINT BloomHorizontalBlurRtvIndex = MaximumFrameBufferCount + 2;
// Bloomの縦のぼかしへのRender Target ViewのHeapの末尾からの位置。
constexpr UINT BloomVerticalBlurRtvIndex = MaximumFrameBufferCount + 3;
// HDR Fog出力のRTV Slotを保持する。
constexpr UINT FogColorRtvIndex = MaximumFrameBufferCount + 6;
// 画面へ出すBack BufferとTextureの形式。
constexpr DXGI_FORMAT ColorBufferFormat = DXGI_FORMAT_R8G8B8A8_UNORM;
// 場面を描くHDRの色の形式。
constexpr DXGI_FORMAT SceneColorFormat = DXGI_FORMAT_R16G16B16A16_FLOAT;
// 深度Bufferの形式（32bitの深度と8bitのステンシル）。
constexpr DXGI_FORMAT DepthBufferFormat = DXGI_FORMAT_D32_FLOAT_S8X24_UINT;
// 深度Bufferの資源の形式。深度をShaderからも読めるよう型なしで作る。
constexpr DXGI_FORMAT DepthResourceFormat = DXGI_FORMAT_R32G8X24_TYPELESS;
// 深度をShaderから読むViewの形式。
constexpr DXGI_FORMAT DepthReadFormat = DXGI_FORMAT_R32_FLOAT_X8X24_TYPELESS;
// 場面の深度を読み取り専用で結ぶDSVの、DSV Heapの位置。
constexpr UINT SceneDepthReadOnlyDsvIndex = 2;

// 尾の先端（一番古い位置）の不透明度。
constexpr float ParticleTrailBaseAlpha = 0.08f;
// 尾の根元へ向けて足す不透明度。
constexpr float ParticleTrailFadeAlphaScale = 0.28f;
// 尾の先端の太さの倍率。
constexpr float ParticleTrailBaseSizeScale = 0.5f;
// 尾の根元へ向けて足す太さの倍率。
constexpr float ParticleTrailFadeSizeScale = 0.7f;
// Modelが無いことを表す番号。
constexpr UINT InvalidModelIndex = std::numeric_limits<UINT>::max();
// Modelと全画面のRoot Signatureで、Materialの任意名のTextureの最初の枠を受け取るRoot Parameterの番号。
constexpr UINT CustomTextureRootIndex = 15;
// Modelと全画面のRoot SignatureのRoot Parameterの数。
constexpr UINT ModelRootParameterCount = CustomTextureRootIndex + MaterialCustomTextureCount;
// Modelと全画面のRoot SignatureのTextureの範囲の数（標準の8と任意名の枠）。
constexpr UINT ModelTextureRangeCount = 8 + MaterialCustomTextureCount;
// 粒1つが本体と尾で使う頂点の最大数（板1枚と尾の帯をそれぞれ6頂点で描く）。
constexpr UINT ParticleVerticesPerParticle = (1 + ParticleEffectTrailSampleCount) * 6;
// MeshColliderの三角形とQueryの線を、Particleで使い切らないよう予約する頂点数。
constexpr UINT PhysicsDebugMaxVertexCount = 65536;
// 物理のDebug表示で、円を描く線の分割数。
constexpr UINT PhysicsDebugCurveSegmentCount = 24;
// Deviceを作る時に試す機能Level。高い順。
constexpr std::array<D3D_FEATURE_LEVEL, 5> FeatureLevels = {

    D3D_FEATURE_LEVEL_12_2, D3D_FEATURE_LEVEL_12_1, D3D_FEATURE_LEVEL_12_0, D3D_FEATURE_LEVEL_11_1,
    D3D_FEATURE_LEVEL_11_0

};

/// <summary>
/// Back Buffer1枚分のCommand Allocatorと、その描画が終わったか分かるFenceの値。
/// </summary>
struct FrameContext {

	// このBack BufferのCommand Allocator。
	ComPtr<ID3D12CommandAllocator> commandAllocator;
	// このBack Bufferの描画が終わったと分かるFenceの値。
	uint64_t fenceValue = 0;

};

/// <summary>
/// 画面と同じ大きさの描画先Textureと、そこへ描くRTV・Shaderから読むSRVの組。
/// </summary>
struct ScreenTarget {

	// 描画先のTexture。
	ComPtr<ID3D12Resource> texture;
	// 描き込む時に使うRender Target View。
	D3D12_CPU_DESCRIPTOR_HANDLE rtv{};
	// Shaderから読む時に使うViewのGPU側の位置。
	D3D12_GPU_DESCRIPTOR_HANDLE srv{};

};

/// <summary>
/// GPUへの転送1回分のCommand Listと、転送が終わるまで残す中間Buffer。
/// </summary>
struct ResourceUploadContext {

	// 転送のCommand Allocator。
	ComPtr<ID3D12CommandAllocator> commandAllocator;
	// 転送の命令を記録するCommand List。
	ComPtr<ID3D12GraphicsCommandList> commandList;
	// 転送が終わるまで残す中間Buffer。
	std::vector<ComPtr<ID3D12Resource>> uploadBuffers;
	// この転送が終わったと分かるFenceの値。
	uint64_t fenceValue = 0;

};

/// <summary>
/// 転送を待っているTexture1枚と、その画素を入れた中間Buffer。
/// </summary>
struct PreparedTextureUpload {

	// 作ったGPUのTexture。
	TextureResource texture;
	// 画素を書き込む転送元の中間Buffer。
	ComPtr<ID3D12Resource> uploadResource;
	// 中間Buffer内での画素の並び（行の間隔など）。
	D3D12_PLACED_SUBRESOURCE_FOOTPRINT layout{};
	// 画素の行の数。
	UINT rowCount = 0;
	// 中間Bufferの大きさ（バイト）。
	UINT64 uploadBufferSize = 0;
	// 画素を書き込む先。閉じた後はnullptr。
	std::uint8_t *mappedData = nullptr;

};

/// <summary>
/// 同じModelの配置をまとめてInstancingで描く群。固定のInstance Bufferと可視範囲を持つ。
/// </summary>
struct InstancedModelGroup {

	// 配置群の属するレイヤー（ビットの組）を保持する。レイヤーの深度に含めるかで、深度を写す前後どちらで描くかが決まる。
	std::uint32_t layers = 1;
	// 平行光源の影を落とす配置群かを保持する。
	bool castsShadows = true;
	// GPU固定Bufferと同じ姿勢の境界と各Passの可視範囲を保持する。
	InstanceVisibility visibility;
	// 固定Bufferと同じ順序で保持する個体ごとの表示状態。
	std::vector<std::uint8_t> instanceEnabled;
	// Import後のMesh全体の境界を保持する。
	VisibilityBounds localBounds;
	// まとめたModelの識別名。
	std::string modelKey;
	// 全体のSub Meshの一覧の中での最初の位置。
	UINT subMeshStart = 0;
	// Sub Meshの数。
	UINT subMeshCount = 0;
	// 全体のMaterialの一覧の中での最初の位置。
	UINT materialStart = 0;
	// Materialの数。
	UINT materialCount = 0;
	// Slotごとに差し替える実行時Materialの実行時ID。
	std::vector<std::uint64_t> materialOverrides;
	// 骨の動きで頂点を変形するか。
	bool useSkinning = false;
	// 表情などのMorphで頂点を変形するか。
	bool useMorphTargets = false;
	// 半透明か加算のSub Meshを含むか。
	bool hasNonOpaqueSubMeshes = false;
	// 個体のWorld行列。追加の順。
	std::vector<InstanceData> instances;
	// 半透明を描く時の、Cameraから遠い順の個体。
	std::vector<InstanceData> drawInstances;
	// instancesと同じ順の個体の実行時ID。
	std::vector<std::uint64_t> instanceIds;
	// 動かない個体のWorld行列を一度だけ送るBuffer。
	ComPtr<ID3D12Resource> instanceBuffer;
	// instanceBufferのView。
	D3D12_VERTEX_BUFFER_VIEW instanceBufferView{};
	// Back Bufferごとの、毎Frame書き換えるWorld行列のBuffer。
	std::array<ComPtr<ID3D12Resource>, MaximumFrameBufferCount> instanceBuffers;
	// instanceBuffersのView。
	std::array<D3D12_VERTEX_BUFFER_VIEW, MaximumFrameBufferCount> instanceBufferViews{};
	// instanceBuffersの、CPUから書き込む先。
	std::array<uint8_t *, MaximumFrameBufferCount> instanceBufferMappedData{};
	// 頂点を動かすBone。
	std::vector<BoneInfo> bones;
	// Skeleton Nodeの木。
	std::vector<SkeletonNode> skeletonNodes;
	// 再生できるAnimation。
	AnimationClipList animationClips;
	// 全個体で共有するAnimationの再生状態。
	AnimationPlaybackState animationPlayback;
	// 使えるMorph Targetの名前。
	std::vector<std::string> morphTargetNames;
	// 全個体で共有するMorphの再生状態。
	MorphPlaybackState morphPlayback;
	// Nodeごとに、物理の姿勢でAnimationを上書きするか（0か1）。
	std::vector<char> swayLocalOverrideEnabled;
	// Nodeごとの、物理から求めた親から見た変換。
	std::vector<DirectX::XMFLOAT4X4> swayLocalOverrides;
	// Animationの上へ重ねるNodeごとのLocal回転Offsetが有効かを保持する。
	std::vector<char> poseRotationEnabled;
	// Animationの上へ重ねるNodeごとのLocal回転Offset（Quaternion）を保持する。
	std::vector<DirectX::XMFLOAT4> poseRotationOffsets;
	// Rootの変換の逆行列。
	DirectX::XMFLOAT4X4 rootInverseTransform;
	// 読み込んだ空間から配置に使う空間への変換。
	DirectX::XMFLOAT4X4 normalizationTransform;
	// Back Bufferごとの群の場面の定数Buffer。
	std::vector<ComPtr<ID3D12Resource>> constantBuffers;
	// constantBuffersの、CPUから書き込む先。
	std::vector<uint8_t *> constantBufferMappedData;
	// Back BufferごとのBoneの行列の定数Buffer。
	std::vector<ComPtr<ID3D12Resource>> skinningConstantBuffers;
	// skinningConstantBuffersの、CPUから書き込む先。
	std::vector<uint8_t *> skinningConstantBufferMappedData;
	// GPU Instancingを使わない時の、個体ごと・Back Bufferごとの定数Buffer。
	std::vector<std::vector<ComPtr<ID3D12Resource>>> nonInstancedConstantBuffers;
	// nonInstancedConstantBuffersの、CPUから書き込む先。
	std::vector<std::vector<uint8_t *>> nonInstancedConstantBufferMappedData;

};

/// <summary>
/// 全Modelで共有する頂点・Index・Morphの差分。Modelごとの範囲はSub Meshが持つ。
/// </summary>
struct MeshGeometry {

	// 全Modelの頂点を保持する。
	std::vector<Vertex> vertices;
	// 共有の頂点の番号に直したIndexを保持する。
	std::vector<uint32_t> indices;
	// 全ModelのMorph Targetの頂点の差分を保持する。
	std::vector<MorphVertexDelta> morphVertexDeltas;

};

/// <summary>
/// 読み込んだModel1つが、共有の頂点・Sub Mesh・Materialの一覧のどこにあるか。
/// </summary>
struct LoadedModelInfo {

	// Import後の頂点と同じ座標の境界を保持する。
	VisibilityBounds localBounds;
	// 全体のSub Meshの一覧の中での最初の位置。
	UINT subMeshStart = 0;
	// Sub Meshの数。
	UINT subMeshCount = 0;
	// 全体のMaterialの一覧の中での最初の位置。
	UINT materialStart = 0;
	// Materialの数。
	UINT materialCount = 0;
	// Boneの数。
	UINT boneCount = 0;
	// 配置に使う空間での最下点の高さ。
	float boundsMinY = 0.0f;
	// 標準形状の種類。FileのModelはNone。
	DefaultModelType defaultModel = DefaultModelType::None;
	// 骨の動きで頂点を変形するか。
	bool useSkinning = false;
	// 表情などのMorphで頂点を変形するか。
	bool useMorphTargets = false;
	// 頂点を動かすBone。
	std::vector<BoneInfo> bones;
	// Skeleton Nodeの木。
	std::vector<SkeletonNode> skeletonNodes;
	// 再生できるAnimation。
	AnimationClipList animationClips;
	// 使えるMorph Targetの名前。
	std::vector<std::string> morphTargetNames;
	// Rootの変換の逆行列。
	DirectX::XMFLOAT4X4 rootInverseTransform;
	// 読み込んだ空間から配置に使う空間への変換。
	DirectX::XMFLOAT4X4 normalizationTransform;

};

/// <summary>
/// C APIから作ったModelの定義。GPU資源を作り直しても、実行中の状態を引き継ぐために持つ。
/// </summary>
struct RuntimeModelDefinition {

	// Renderer外からModelを識別するRuntime IDを保持する。
	std::uint64_t id = 0;
	// Model再構築時にも再利用するImport / Transform / Physics設定を保持する。
	ModelLoadSettings settings;
	// GPU再構築を跨いで固定PoseとInstance色を維持する。
	ModelVisualState visual;
	// Slotごとに差し替えたRuntime Material IDを保持する。0はDefault Materialを表す。
	std::vector<std::uint64_t> materialOverrides;
	// Model Resource再構築を跨いで維持するAnimation再生時間・速度・Loop状態を保持する。
	AnimationPlaybackState animationPlayback;
	// SetMorphを呼んだ順番とWeightを保持し、Model再構築後に同じCategory状態を復元する。
	std::vector<std::pair<std::string, float>> morphRequests;
	// 名前とWeightを独立合成で復元するかを保持する。
	bool independentMorphs = false;
	// falseの間はModel ResourceとAnimation状態を保持したまま描画対象から除外する。
	bool enabled = true;

};

/// <summary>
/// 今結び付けている描画先の形・View・Viewport。
/// </summary>
/// <summary>
/// ゲーム側が作った描画先。画面と同じ大きさのHDRの色と、必要なら深度を持つ。
/// </summary>
/// <summary>
/// 今結び付けている描画先の形・View・Viewportをまとめる構造体。
/// </summary>
struct BoundRenderTarget {

	// 描画先の形。Pipeline Stateを選ぶのに使う。
	RenderTargetLayout layout;
	// 色のRender Target View。
	std::array<D3D12_CPU_DESCRIPTOR_HANDLE, MaxRenderTargetCount> rtvs{};
	// 深度のView。ptrが0なら深度なし。
	D3D12_CPU_DESCRIPTOR_HANDLE dsv{};
	// 描画範囲。
	D3D12_VIEWPORT viewport{};
	// 切り抜き範囲。
	D3D12_RECT scissor{};

};

/// <summary>
/// 場面以外のCameraで描く間のView行列・投影行列・位置。
/// </summary>
struct DrawCameraState {

	// View行列。
	DirectX::XMFLOAT4X4 view;
	// 投影行列。
	DirectX::XMFLOAT4X4 projection;
	// Cameraの位置。
	DirectX::XMFLOAT3 eye;

};

struct RenderTextureResource {

	// C APIへ返した実行時ID。
	std::uint64_t id = 0;
	// 深度も持つか。
	bool withDepth = false;
	// 固定の横幅。0なら画面の大きさにscreenScaleを掛ける。
	UINT fixedWidth = 0;
	// 固定の縦幅。
	UINT fixedHeight = 0;
	// 画面の大きさへ掛ける倍率。
	float screenScale = 1.0f;
	// 今の横幅。
	UINT width = 0;
	// 今の縦幅。
	UINT height = 0;
	// 色の形式。
	DXGI_FORMAT colorFormat = DXGI_FORMAT_R16G16B16A16_FLOAT;
	// 色のTexture。描画先でない間はShaderから読める状態にしておく。
	ComPtr<ID3D12Resource> color;
	// 深度のTexture。withDepthの時だけ作る。
	ComPtr<ID3D12Resource> depth;
	// 色のRender Target Viewを置くHeap。
	ComPtr<ID3D12DescriptorHeap> rtvHeap;
	// 深度のViewを置くHeap。
	ComPtr<ID3D12DescriptorHeap> dsvHeap;
	// 色をShaderから読むViewの、Texture枠の番号。
	UINT textureIndex = InvalidTextureIndex;

};

struct RuntimeMaterialResource {

	// C APIへ返した実行時ID。
	std::uint64_t id = 0;
	// 色・Texture・合成の設定。
	Material material;
	// 使う標準のShaderの名前。Custom Shaderなら空。
	std::string builtinShader = "Phong";
	// MaterialでCustom Shaderを指定しているか。
	bool customShader = false;
	// Custom ShaderのPack内のPath。
	std::filesystem::path customShaderPath;
	// Custom ShaderのCSO。
	std::vector<std::uint8_t> customPixelShader;

};

/// <summary>
/// C APIへ渡したSprite1つ。Textureと描く値を持つ。
/// </summary>
struct RuntimeSprite {

	// C ABIからSpriteを識別するRuntime IDを保持する。
	std::uint64_t id = 0;
	// 共有Texture Cache内で参照するSRV Descriptor Indexを保持する。
	UINT textureIndex = InvalidTextureIndex;
	// 同一画像を複数Spriteで再利用し、破棄後のTexture GC判定にも使うCache Keyを保持する。
	std::wstring textureCacheKey;
	// 固定領域のUV計算と画像内の範囲検証に使う元画像の寸法を保持する。
	DirectX::XMFLOAT2 textureSize = {1.0f, 1.0f};
	// Position / Size / Color / Layer / Visibilityの現在値を保持する。
	CoreSpriteData data{};
	// 差し替えたPixel ShaderのPipeline State。標準で描く時はnull。
	ID3D12PipelineState *customPipeline = nullptr;
	// 差し替えたPixel Shaderへ渡す値。
	SpriteShaderParameters shaderParameters{};

};

/// <summary>
/// 元画像の中央に伸縮可能な領域が残るかを検証する。
/// </summary>
/// <param name="data">Spriteの描画設定</param>
/// <param name="textureSize">元画像のPixel寸法</param>
inline void ValidateSpriteTexture(const CoreSpriteData &data, const DirectX::XMFLOAT2 &textureSize) {

	if (data.sliced != 0 && (data.sliceBorders[0] + data.sliceBorders[2] >= textureSize.x ||
	                         data.sliceBorders[1] + data.sliceBorders[3] >= textureSize.y)) {

		throw std::invalid_argument("Spriteのスライス境界は元テクスチャの内側に収め、中央領域を残してください。");

	}

}

/// <summary>
/// TextureのPathを、Cacheのキーに使う小文字のPathへそろえる。
/// </summary>
/// <param name="path">正規化するTextureのPath</param>
/// <returns>正規化したTexture Cache Keyを返す。</returns>
inline std::wstring NormalizeTextureCacheKey(const std::filesystem::path &path) {

	std::wstring key = path.lexically_normal().generic_wstring();
	std::transform(key.begin(), key.end(), key.begin(), [](wchar_t character) {

		return character >= L'A' && character <= L'Z' ? static_cast<wchar_t>(character - L'A' + L'a') : character;

	});
	return key;

}

/// <summary>
/// 同じTextureと合成方法の粒を1回で描く範囲。
/// </summary>
struct ParticleDrawBatch {

	// 使うTextureのDescriptorの番号。
	UINT textureIndex = InvalidTextureIndex;
	// 粒の頂点Bufferの中での最初の頂点の位置。
	UINT startVertex = 0;
	// 1回で描く頂点の数。
	UINT vertexCount = 0;
	// アルファ合成の粒かを保持する。
	bool alpha = false;

};

/// <summary>
/// 描くSub Mesh1つ。個体・Sub Mesh・パスの番号と、並べ替えに使う距離を持つ。
/// </summary>
struct ModelSubMeshDrawItem {

	// 描くModelの個体の番号。
	UINT modelIndex = 0;
	// 全体のSub Meshの一覧の中での番号。
	UINT subMeshIndex = 0;
	// Cameraからの距離の2乗。半透明を奥から描く順に使う。
	float distanceSquared = 0.0f;
	// 描くパスの番号。0が本体。
	UINT passIndex = 0;

};

/// <summary>
/// Instancingで描くSub Mesh1つ。
/// </summary>
struct InstancedSubMeshDrawItem {

	// 描くInstancingの群の番号。
	UINT groupIndex = 0;
	// 全体のSub Meshの一覧の中での番号。
	UINT subMeshIndex = 0;

};

/// <summary>
/// Debug表示へ渡す音声出力の一覧と、選んでいる出力先。
/// </summary>
struct RenderingAudioDebugData {

	// 選べる出力先の名前を借りて保持する。
	const std::vector<std::string> *outputDeviceNames = nullptr;
	// OSの既定の出力先の名前を借りて保持する。
	const std::string *defaultOutputDeviceName = nullptr;
	// 今の出力先の名前を借りて保持する。
	const std::string *currentOutputDeviceName = nullptr;
	// Debug表示で選んだ出力先の番号。0はOSの既定。
	int selectedOutputDeviceIndex = 0;

};
