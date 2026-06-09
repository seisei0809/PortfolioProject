cbuffer SceneConstantBuffer : register(b0){

	float4x4 worldViewProjection;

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
	output.position = mul(float4(input.position, 1.0f), worldViewProjection);
	output.color = input.color;
	output.texcoord = input.texcoord;
	return output;

}
