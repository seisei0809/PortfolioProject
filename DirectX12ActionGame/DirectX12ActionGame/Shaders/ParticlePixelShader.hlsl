float4 PSMain(
	float4 position : SV_POSITION,
	float4 color : COLOR,
	float2 texcoord : TEXCOORD) : SV_TARGET{

	return color;

}
