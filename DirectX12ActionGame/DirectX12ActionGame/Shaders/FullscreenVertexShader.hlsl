struct VSOutput{

	float4 position : SV_POSITION;
	float2 texcoord : TEXCOORD;

};

VSOutput VSMain(uint vertexId : SV_VertexID){

	VSOutput output;

	float2 positions[6] = {
		float2(-1.0f, -1.0f),
		float2(-1.0f, 1.0f),
		float2(1.0f, -1.0f),
		float2(1.0f, -1.0f),
		float2(-1.0f, 1.0f),
		float2(1.0f, 1.0f)
	};

	float2 texcoords[6] = {
		float2(0.0f, 1.0f),
		float2(0.0f, 0.0f),
		float2(1.0f, 1.0f),
		float2(1.0f, 1.0f),
		float2(0.0f, 0.0f),
		float2(1.0f, 0.0f)
	};

	output.position = float4(positions[vertexId], 0.0f, 1.0f);
	output.texcoord = texcoords[vertexId];
	return output;

}
