Texture2D particleTexture : register(t0);
SamplerState particleSampler : register(s2);

float4 PSMain(
	float4 position : SV_POSITION,
	float4 color : COLOR,
	float2 texcoord : TEXCOORD) : SV_TARGET{

	// RibbonのUV.xは負の値で識別し、幅方向だけを柔らかく減衰する。
	if (texcoord.x < 0.0f) {

		float edge = saturate(1.0f - abs(texcoord.y * 2.0f - 1.0f));
		return float4(color.rgb, color.a * smoothstep(0.0f, 0.5f, edge));

	}
	float4 textureColor = particleTexture.Sample(particleSampler, texcoord);
	return color * textureColor;

}
