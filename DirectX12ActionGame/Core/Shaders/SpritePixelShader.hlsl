Texture2D spriteTexture : register(t0);
SamplerState spriteSampler : register(s0);

struct PSInput{

	float4 position : SV_POSITION;
	float4 color : COLOR;
	float2 texcoord : TEXCOORD;
	float signedDistanceField : SDF;
	float2 radialFill : RADIAL;

};

// 扇形の境界の最小幅（全周に対する割合）を保持する。
static const float RadialMinimumEdgeWidth = 1.0f / 1024.0f;
// 12時の継ぎ目で境界幅が広がりすぎないように、境界幅の上限（全周に対する割合）を保持する。
static const float RadialMaximumEdgeWidth = 0.01f;
// 円周の全角（2π）を保持する。
static const float RadialTwoPi = 6.28318530718f;

// 中心からの角度を12時基準（時計回り）の全周の割合へ変換し、表示割合の内側を1、外側を0として返す。
// x は切り取りの有効フラグ（0か1）、y は表示割合（0から1）。無効な時は1を返す。
float RadialCoverage(float2 texcoord, float2 radialFill) {

	const float2 centered = texcoord - float2(0.5f, 0.5f);
	// atan2(x, -y) は12時で0になり時計回りに増えるため、全周で割って0から1の割合にする。
	const float turn = frac(atan2(centered.x, -centered.y) / RadialTwoPi);
	// 1ピクセル分の変化量を境界幅にし、12時の継ぎ目で幅が暴れないように上下を制限する。
	const float edgeWidth = clamp(fwidth(turn) * 0.5f, RadialMinimumEdgeWidth, RadialMaximumEdgeWidth);
	const float fill = saturate(radialFill.y);
	const float inside = 1.0f - smoothstep(fill - edgeWidth, fill + edgeWidth, turn);
	// 割合0は何も表示せず、割合1は全体を表示する。分岐を使わず微分の計算を揃える。
	const float empty = step(fill, 0.0f);
	const float full = step(1.0f, fill);
	const float coverage = lerp(lerp(inside, 0.0f, empty), 1.0f, full);
	return lerp(1.0f, coverage, saturate(radialFill.x));

}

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
	float4 result = lerp(
		imageColor,
		sdfColor,
		saturate(input.signedDistanceField));
	result.a *= RadialCoverage(input.texcoord, input.radialFill);
	return result;

}
