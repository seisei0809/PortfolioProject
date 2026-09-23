Texture2D sceneTexture : register(t0);
SamplerState linearSampler : register(s2);

cbuffer FullscreenConstants : register(b1){

	float4 diffuseColor;
	float4 ambientColor;
	float4 specularColor;
	float4 emissiveColor;
	float4 shadeColor;
	float4 materialOptions;
	float4 customParameters0;
	float4 customParameters1;

};

float4 PSMain(float4 position : SV_POSITION, float2 texcoord : TEXCOORD) : SV_TARGET{

	float4 sceneColor = sceneTexture.Sample(linearSampler, texcoord);
	float luminance = dot(sceneColor.rgb, float3(0.2126f, 0.7152f, 0.0722f));
	float3 monochrome = float3(luminance, luminance, luminance);
	float3 result = lerp(sceneColor.rgb, monochrome, saturate(customParameters0.x));

	return float4(result, sceneColor.a);

}
