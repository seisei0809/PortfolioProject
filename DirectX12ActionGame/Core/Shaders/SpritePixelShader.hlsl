Texture2D spriteTexture : register(t0);
SamplerState spriteSampler : register(s0);

struct PSInput{

	float4 position : SV_POSITION;
	float4 color : COLOR;
	float2 texcoord : TEXCOORD;
	float signedDistanceField : SDF;

};

float4 PSMain(PSInput input) : SV_TARGET{

	const float4 textureColor = spriteTexture.Sample(spriteSampler, input.texcoord);
	const float distanceToEdge = textureColor.a;
	const float sdfEdge = 112.0f / 255.0f;
	const float smoothingWidth = max(fwidth(distanceToEdge) * 0.5f, 1.0f / 255.0f);
	const float sdfAlpha = smoothstep(
		sdfEdge - smoothingWidth,
		sdfEdge + smoothingWidth,
		distanceToEdge);
	const float4 imageColor = input.color * textureColor;
	const float4 sdfColor = float4(
		input.color.rgb * textureColor.rgb,
		input.color.a * sdfAlpha);
	return lerp(
		imageColor,
		sdfColor,
		saturate(input.signedDistanceField));

}
