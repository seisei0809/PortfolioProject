cbuffer ScreenConstants : register(b0){

	float2 viewportSize;

};

struct VSInput{

	float2 position : POSITION;
	float4 color : COLOR;
	float2 texcoord : TEXCOORD;
	float signedDistanceField : SDF;
	float2 radialFill : RADIAL;

};

struct VSOutput{

	float4 position : SV_POSITION;
	float4 color : COLOR;
	float2 texcoord : TEXCOORD;
	float signedDistanceField : SDF;
	float2 radialFill : RADIAL;

};

VSOutput VSMain(VSInput input){

	VSOutput output;
	const float2 normalizedPosition = input.position / viewportSize;
	output.position = float4(
		normalizedPosition.x * 2.0f - 1.0f,
		1.0f - normalizedPosition.y * 2.0f,
		0.0f,
		1.0f);
	output.color = input.color;
	output.texcoord = input.texcoord;
	output.signedDistanceField = input.signedDistanceField;
	output.radialFill = input.radialFill;
	return output;

}
