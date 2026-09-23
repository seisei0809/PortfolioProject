Texture2D sceneTexture : register(t0);
SamplerState linearSampler : register(s2);

cbuffer FullscreenConstants : register(b1){

	float4 fullscreenParams;

};

float4 PSMain(float4 position : SV_POSITION, float2 texcoord : TEXCOORD) : SV_TARGET{

	float4 sceneColor = sceneTexture.Sample(linearSampler, texcoord);
	float threshold = fullscreenParams.x;
	float knee = max(fullscreenParams.y, 0.0001f);

	float brightness = dot(sceneColor.rgb, float3(0.2126f, 0.7152f, 0.0722f));
	float soft = saturate((brightness - threshold) / knee);
	float extractRate = soft * soft;

	return float4(sceneColor.rgb * extractRate, 1.0f);

}
