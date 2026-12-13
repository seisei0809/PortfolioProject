// ゲームの縁取り。Coreのモデル単体の画面処理（体だけの深度）を使い、体の外側の画素へ縁を描く。
#ifndef OUTLINE_INCLUDED
#define OUTLINE_INCLUDED

#include "../../../Core/Shaders/ModelScreenPass.hlsli"

// 縁の太さに対する濃さと、一番近い体の深度
struct OutlineSample {

	float coverage;
	float depth;

};

// 周りの体までの距離を調べ、縁に入る画素の濃さを求める。体の上と、太さより離れた画素は描かない。
OutlineSample SampleOutline(float2 position) {

	int2 pixel = int2(position);
	clip(LoadIsolatedDepth(pixel) < 1.0f ? -1.0f : 1.0f);
	float width = ModelScreenMarginPixels();
	int reach = (int)ceil(width + 0.5f);
	float nearest = width + 1.0f;
	float depth = 1.0f;
	for (int y = -reach; y <= reach; ++y) {

		for (int x = -reach; x <= reach; ++x) {

			float value = LoadIsolatedDepth(pixel + int2(x, y));
			float distance = length(float2(x, y));
			// 画面の外を読むと0が返るので、体として数えない。
			if (value > 0.0f && value < 1.0f && distance < width + 0.5f) {

				nearest = min(nearest, distance);
				depth = min(depth, value);

			}

		}

	}

	OutlineSample result;
	result.coverage = saturate(width + 0.5f - nearest);
	clip(result.coverage - 0.001f);
	result.depth = depth;
	return result;

}

#endif
