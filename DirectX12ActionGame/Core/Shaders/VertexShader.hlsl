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
	float3 normal : NORMAL;
		float4 tangent : TANGENT;
	float2 texcoord : TEXCOORD;

};

struct PSInput{

	float4 position : SV_POSITION;
	float3 worldPosition : TEXCOORD1;
	float4 lightClipPosition : TEXCOORD2;
	float4 color : COLOR;
	float3 normal : NORMAL;
		float4 tangent : TANGENT;
	float2 texcoord : TEXCOORD;

};

PSInput VSMain(VSInput input){

	PSInput output;
	float4 worldPosition = mul(float4(input.position, 1.0f), world);
	output.position = mul(float4(input.position, 1.0f), worldViewProjection);
	output.worldPosition = worldPosition.xyz;
	output.lightClipPosition = mul(float4(input.position, 1.0f), lightWorldViewProjection);
	output.color = input.color;
	output.normal = normalize(mul(float4(input.normal, 0.0f), world).xyz);
		output.tangent = float4(
			normalize(mul(float4(input.tangent.xyz, 0.0f), world).xyz),
			input.tangent.w);
	output.texcoord = input.texcoord;
	return output;

}
