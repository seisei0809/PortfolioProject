#pragma once

// Material・Texture・合成方法の型。

// Materialの既定Shininess値。
inline constexpr float DefaultShininess = 32.0f;

// Toon Shadow判定に使う既定Threshold値。
inline constexpr float DefaultShadowThreshold = 0.45f;

// Toon Shadow境界を補間する既定Smoothness値。
inline constexpr float DefaultShadowSmoothness = 0.08f;

// Specular反射へ掛ける既定Strength値。
inline constexpr float DefaultSpecularStrength = 0.35f;

// Textureが未設定であることを表すIndex値。
inline constexpr UINT InvalidTextureIndex = UINT_MAX;

/// <summary>
/// BlendModeで使用する列挙値を定義する。
/// </summary>
enum class BlendMode {

	Opaque,
	Transparent,
	Additive

};

/// <summary>
/// RenderModeで使用する列挙値を定義する。
/// </summary>
enum class RenderMode {

	Phong,
	Normal

};

/// <summary>
/// TextureResourceで受け渡すDataをまとめる構造体。
/// </summary>
struct TextureResource {

	// GPUのTexture。
	ComPtr<ID3D12Resource> resource;
	// ShaderがTextureを読むためのViewの、GPUから見た位置。
	D3D12_GPU_DESCRIPTOR_HANDLE srvGpuHandle{};

};

/// <summary>
/// MaterialConstantsで受け渡すDataをまとめる構造体。
/// </summary>
struct MaterialConstants {

	// 光が当たった面の基本の色（RGBA）。
	float diffuseColor[4] = {1.0f, 1.0f, 1.0f, 1.0f};
	// 環境光で照らされる分の色（RGBA）。
	float ambientColor[4] = {0.25f, 0.25f, 0.25f, 1.0f};
	// 鏡面反射の色（RGBA）。
	float specularColor[4] = {0.0f, 0.0f, 0.0f, 1.0f};
	// 光源に関係なく足す発光の色（RGBA）。
	float emissiveColor[4] = {0.0f, 0.0f, 0.0f, 1.0f};
	// Toonの影の側に掛ける色（RGBA）。
	float shadeColor[4] = {1.0f, 1.0f, 1.0f, 1.0f};
	// 光沢の鋭さ・影になる明るさの閾値・影の境目のぼかし・鏡面反射の強さの順の値。
	float options[4] = {DefaultShininess, DefaultShadowThreshold, DefaultShadowSmoothness, DefaultSpecularStrength};
	// Custom Shader向けにFloat4を4組まで保持する。描画時はFrame別CBVへ転送する。
	float customParameters[16] = {};
	// Normal MapのMaterial固有Strengthを保持する。
	float normalStrength = 1.0f;
	// 透明画素をDepthと影から除外するAlpha閾値を保持する。0なら切り抜かない。
	float alphaCutoff = 0.0f;

};

/// <summary>
/// Materialで受け渡すDataをまとめる構造体。
/// </summary>
struct Material {

	// Shaderへ渡す色と係数。
	MaterialConstants constants;
	// 基本の色のTextureのPath。空なら白を使う。
	std::filesystem::path baseTexturePath;
	// 影の側の色のTextureのPath。空なら基本の色のTextureを使う。
	std::filesystem::path shadowTexturePath;
	// 鏡面反射の強さのTextureのPath。空なら白を使う。
	std::filesystem::path specularTexturePath;
	// 発光のTextureのPath。空なら黒を使う。
	std::filesystem::path emissionTexturePath;
	// 法線MapのPath。空なら平らな法線を使う。
	std::filesystem::path normalTexturePath;
	// 標準のShaderの代わりに使うPixel ShaderのPath。空なら標準を使う。
	std::filesystem::path customShaderPath;
	// 影の深度を書く時に使うCustom Pixel ShaderのPathを保持する。空なら既定の影を使う。
	std::filesystem::path customShadowShaderPath;
	// 基本の色のTextureの、Descriptorの番号。
	UINT baseTextureIndex = InvalidTextureIndex;
	// 影の側の色のTextureの、Descriptorの番号。
	UINT shadowTextureIndex = InvalidTextureIndex;
	// 鏡面反射の強さのTextureの、Descriptorの番号。
	UINT specularTextureIndex = InvalidTextureIndex;
	// 発光のTextureの、Descriptorの番号。
	UINT emissionTextureIndex = InvalidTextureIndex;
	// 法線Mapの、Descriptorの番号。
	UINT normalTextureIndex = InvalidTextureIndex;
	// 描くか。
	bool visible = true;
	// 背景との合成方法。
	BlendMode blendMode = BlendMode::Opaque;
	// Slotの元TextureとDiffuse色を演出Materialへ引き継ぐかを保持する。
	bool inheritSurface = false;
	// inheritSurfaceに加え、元Slotの影色・反射・発光・Normal MapのTextureと照明定数も引き継ぐかを保持する。
	bool inheritLighting = false;
	// Import時のSlot名を小文字で保持する。
	std::string sourceSlotName;
	// 演出の対象を元のOpaque Slotだけに限るかを保持する。
	bool opaqueSurfaceOnly = false;
	// 演出を重ねない元Slotの小文字名を保持する。
	std::unordered_set<std::string> excludedSourceSlots;

};

/// <summary>
/// ImageDataで受け渡すDataをまとめる構造体。
/// </summary>
struct ImageData {

	// 画像の幅（pixel）。
	UINT width = 0;
	// 画像の高さ（pixel）。
	UINT height = 0;
	// 左上から1行ずつ並べたRGBA8の画素。
	std::vector<std::uint8_t> pixels;

};

/// <summary>
/// MaterialOverrideで受け渡すDataをまとめる構造体。
/// </summary>
struct MaterialOverride {

	// JSONで拡散色を指定したか。
	bool hasDiffuseColor = false;
	// JSONで環境色を指定したか。
	bool hasAmbientColor = false;
	// JSONで反射色を指定したか。
	bool hasSpecularColor = false;
	// JSONで発光色を指定したか。
	bool hasEmissiveColor = false;
	// JSONで影の色を指定したか。
	bool hasShadeColor = false;
	// JSONで光沢の鋭さを指定したか。
	bool hasShininess = false;
	// JSONで影になる境目を指定したか。
	bool hasShadowThreshold = false;
	// JSONで影の境目のなめらかさを指定したか。
	bool hasShadowSmoothness = false;
	// JSONで反射の強さを指定したか。
	bool hasSpecularStrength = false;
	// JSONで法線Mapの強さを指定したか。
	bool hasNormalStrength = false;
	// JSONで表示するかを指定したか。
	bool hasVisible = false;
	// JSONで合成方法を指定したか。
	bool hasBlendMode = false;
	// 上書きする基本の色（RGBA）。hasDiffuseColorがtrueの時に使う。
	float diffuseColor[4]{};
	// 上書きする環境光の色（RGBA）。hasAmbientColorがtrueの時に使う。
	float ambientColor[4]{};
	// 上書きする鏡面反射の色（RGBA）。hasSpecularColorがtrueの時に使う。
	float specularColor[4]{};
	// 上書きする発光の色（RGBA）。hasEmissiveColorがtrueの時に使う。
	float emissiveColor[4]{};
	// 上書きするToonの影の色（RGBA）。hasShadeColorがtrueの時に使う。
	float shadeColor[4]{};
	// 上書きする光沢の鋭さ。hasShininessがtrueの時に使う。
	float shininess = DefaultShininess;
	// 上書きする、影になる明るさの閾値。hasShadowThresholdがtrueの時に使う。
	float shadowThreshold = DefaultShadowThreshold;
	// 上書きする影の境目のぼかし。hasShadowSmoothnessがtrueの時に使う。
	float shadowSmoothness = DefaultShadowSmoothness;
	// 上書きする鏡面反射の強さ。hasSpecularStrengthがtrueの時に使う。
	float specularStrength = DefaultSpecularStrength;
	// 上書きする法線Mapの強さ。hasNormalStrengthがtrueの時に使う。
	float normalStrength = 1.0f;
	// 描くか。
	bool visible = true;
	// 上書きする合成方法。hasBlendModeがtrueの時に使う。
	BlendMode blendMode = BlendMode::Opaque;
	// 上書きする基本の色のTexture。空なら上書きしない。
	std::filesystem::path baseTexturePath;
	// 上書きする影の側の色のTexture。空なら上書きしない。
	std::filesystem::path shadowTexturePath;
	// 上書きする鏡面反射の強さのTexture。空なら上書きしない。
	std::filesystem::path specularTexturePath;
	// 上書きする発光のTexture。空なら上書きしない。
	std::filesystem::path emissionTexturePath;
	// 上書きする法線Map。空なら上書きしない。
	std::filesystem::path normalTexturePath;

};
