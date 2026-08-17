struct MorphVertexDelta{

	float3 position;
	float3 normal;

};

StructuredBuffer<MorphVertexDelta> morphVertexDeltas : register(t6);

cbuffer MorphConstants : register(b3){

	uint4 morphTargetDataOffsets0;
	uint4 morphTargetDataOffsets1;
	float4 morphWeights0;
	float4 morphWeights1;
	uint morphVertexOffset;
	uint morphVertexCount;
	uint morphActiveTargetCount;
	uint morphPadding;

};

static const uint MorphTargetsPerConstantVector = 4;

float GetMorphVertexMask(uint vertexId){

	const float vertexIndex = (float)vertexId;
	const float firstVertexIndex = (float)morphVertexOffset;
	const float endVertexIndex = (float)(morphVertexOffset + morphVertexCount);
	return
		step(firstVertexIndex, vertexIndex) *
		(1.0f - step(endVertexIndex, vertexIndex));

}

void AccumulateMorphTargetGroup(
	uint vertexId,
	uint firstTargetIndex,
	uint4 targetDataOffsets,
	float4 targetWeights,
	inout float3 positionDelta,
	inout float3 normalDelta){

	const float vertexMask = GetMorphVertexMask(vertexId);
	const uint localVertexIndex = max(vertexId, morphVertexOffset) - morphVertexOffset;

	[unroll]
	for (uint targetIndex = 0; targetIndex < MorphTargetsPerConstantVector; ++targetIndex){

		const float targetMask = step(
			(float)(firstTargetIndex + targetIndex + 1),
			(float)morphActiveTargetCount);
		const float applyMask = vertexMask * targetMask;
		const uint deltaIndex =
			(targetDataOffsets[targetIndex] + localVertexIndex) * (uint)applyMask;
		const float effectiveWeight = targetWeights[targetIndex] * applyMask;
		const MorphVertexDelta vertexDelta = morphVertexDeltas[deltaIndex];
		positionDelta += vertexDelta.position * effectiveWeight;
		normalDelta += vertexDelta.normal * effectiveWeight;

	}

}

void AccumulateMorphPositionGroup(
	uint vertexId,
	uint firstTargetIndex,
	uint4 targetDataOffsets,
	float4 targetWeights,
	inout float3 positionDelta){

	const float vertexMask = GetMorphVertexMask(vertexId);
	const uint localVertexIndex = max(vertexId, morphVertexOffset) - morphVertexOffset;

	[unroll]
	for (uint targetIndex = 0; targetIndex < MorphTargetsPerConstantVector; ++targetIndex){

		const float targetMask = step(
			(float)(firstTargetIndex + targetIndex + 1),
			(float)morphActiveTargetCount);
		const float applyMask = vertexMask * targetMask;
		const uint deltaIndex =
			(targetDataOffsets[targetIndex] + localVertexIndex) * (uint)applyMask;
		const float effectiveWeight = targetWeights[targetIndex] * applyMask;
		positionDelta += morphVertexDeltas[deltaIndex].position * effectiveWeight;

	}

}

void ApplyMorphTarget(
	uint vertexId,
	inout float3 position,
	inout float3 normal){

	float3 positionDelta = 0.0f;
	float3 normalDelta = 0.0f;
	AccumulateMorphTargetGroup(
		vertexId,
		0,
		morphTargetDataOffsets0,
		morphWeights0,
		positionDelta,
		normalDelta);
	AccumulateMorphTargetGroup(
		vertexId,
		MorphTargetsPerConstantVector,
		morphTargetDataOffsets1,
		morphWeights1,
		positionDelta,
		normalDelta);

	position += positionDelta;
	normal = normalize(normal + normalDelta);

}

void ApplyMorphPosition(uint vertexId, inout float3 position){

	float3 positionDelta = 0.0f;
	AccumulateMorphPositionGroup(
		vertexId,
		0,
		morphTargetDataOffsets0,
		morphWeights0,
		positionDelta);
	AccumulateMorphPositionGroup(
		vertexId,
		MorphTargetsPerConstantVector,
		morphTargetDataOffsets1,
		morphWeights1,
		positionDelta);
	position += positionDelta;

}
