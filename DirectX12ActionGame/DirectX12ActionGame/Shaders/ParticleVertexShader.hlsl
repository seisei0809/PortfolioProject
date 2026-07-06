cbuffer SceneConstantBuffer : register(b0){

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
	float4 lightParams;

};

struct VSInput{

	float3 position : POSITION;
	float4 color : COLOR;
	float2 texcoord : TEXCOORD;

};

struct PSInput{

	float4 position : SV_POSITION;
	float4 color : COLOR;
	float2 texcoord : TEXCOORD;

};

PSInput VSMain(VSInput input){

	PSInput output;
    output.position = mul(float4(input.position, 1.0f), viewProjection);
	output.color = input.color;
	output.texcoord = input.texcoord;
	return output;

}
