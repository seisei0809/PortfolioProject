#ifndef MODEL_SHADER_COMMON_INCLUDED
#define MODEL_SHADER_COMMON_INCLUDED

// Modelを描くPixel Shaderが共通で受け取る定数と入力。Custom Shaderもこれをincludeして同じ配置で読む。

// Scene定数で渡す局所光源の最大数
static const uint SceneLightCount = 9;

// 点光源・Spot Lightの位置と範囲、向きと内側の角度、色と外側の角度
struct GpuSceneLight {

	float4 positionRange;
	float4 directionInner;
	float4 colorOuter;

};

cbuffer SceneConstantBuffer : register(b0) {

	float4x4 worldViewProjection;
	float4x4 lightWorldViewProjection;
	float4x4 viewProjection;
	float4x4 lightViewProjection;
	float4x4 world;
	float4 cameraPosition;
	float4 lightPosition;
	float4 lightDirection;
	float4 lightColor;
	float4 ambientLight;
	// x: 縁を描くパスの縁の太さ（画面のPixel）、y: 局所光源数、z: Normal Mapの全体強度、w: 影の濃さ
	float4 lightParams;
	GpuSceneLight sceneLights[SceneLightCount];

};

// C++のMaterialConstantsと同じ並び。customParameters0〜3はCustom Shaderが自由に使う。
cbuffer MaterialConstantBuffer : register(b1) {

	float4 diffuseColor;
	float4 ambientColor;
	float4 specularColor;
	float4 emissiveColor;
	float4 shadeColor;
	// x: 光沢の鋭さ、y: 影の境目、z: 影の境目のぼかし幅、w: 反射の強さ
	float4 materialOptions;
	float4 customParameters0;
	float4 customParameters1;
	float4 customParameters2;
	float4 customParameters3;
	float normalStrength;
	float alphaCutoff;

};

// Model用Vertex Shaderが出力する値
struct PSInput {

	float4 position : SV_POSITION;
	float3 worldPosition : TEXCOORD1;
	float4 lightClipPosition : TEXCOORD2;
	float4 color : COLOR;
	float3 normal : NORMAL;
	float4 tangent : TANGENT;
	float2 texcoord : TEXCOORD;

};

#endif
