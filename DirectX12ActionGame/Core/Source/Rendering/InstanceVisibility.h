#pragma once

#include "SceneTypes.h"
#include "DirectionalShadowProjection.h"

/// <summary>
/// MeshまたはWorldの中心と半辺長で保守的な境界箱を保持する。
/// </summary>
struct VisibilityBounds {

	// 箱の中心を保持する。
	DirectX::XMFLOAT3 center{};
	// 軸ごとの半辺長を保持する。
	DirectX::XMFLOAT3 extents{};
	// 有限の頂点から境界を作れたかを保持する。
	bool valid = false;

};

/// <summary>
/// 同じInstance Bufferから連続して描く範囲を保持する。
/// </summary>
struct InstanceDrawRange {

	// Buffer内の開始個体を保持する。
	UINT first = 0;
	// 連続する可視個体数を保持する。
	UINT count = 0;
	// Passの近い側から描くための深度を保持する。
	float depth = 0;

};

/// <summary>
/// 固定したInstanceの境界を共有し、CameraとLightそれぞれの描画範囲を求める。
/// </summary>
class InstanceVisibility final {
public:
	/// <summary>
	/// Import済み頂点の座標からMesh全体の境界を作る。
	/// </summary>
	/// <param name="vertices">実際に描く頂点</param>
	/// <returns>有限の頂点を囲む境界</returns>
	static VisibilityBounds Measure(const std::vector<Vertex> &vertices);
	/// <summary>
	/// GPUの固定Bufferと同じWorld姿勢で境界を一度だけ用意する。
	/// </summary>
	/// <param name="bounds">Meshの境界</param>
	/// <param name="instances">GPUへ渡す固定Instance</param>
	/// <param name="enabled">固定Bufferと同じ順序の表示状態</param>
	void Prepare(const VisibilityBounds &bounds, const std::vector<InstanceData> &instances,
	             const std::vector<std::uint8_t> &enabled);
	/// <summary>
	/// 固定Bufferを作り直さず、次の可視分類に使う個体の表示状態を変更する。
	/// </summary>
	/// <param name="index">固定Bufferの個体Index</param>
	/// <param name="enabled">表示するか</param>
	void SetEnabled(size_t index, bool enabled);
	/// <summary>
	/// CameraとLightの各Clip空間へ入る個体を連続範囲へまとめる。
	/// </summary>
	/// <param name="camera">Cameraの視点と投影を合成した行列</param>
	/// <param name="light">距離別のLight 視点と投影を合成した行列</param>
	void Update(const DirectX::XMMATRIX &camera,
	            const std::array<DirectX::XMMATRIX, DirectionalShadowCascadeCount> &light);
	/// <summary>
	/// 固定境界が準備済みかを返す。
	/// </summary>
	/// <returns>全個体に境界を用意できた場合true</returns>
	bool IsPrepared() const;
	/// <summary>
	/// 指定Passの連続する可視範囲を返す。
	/// </summary>
	/// <param name="shadow">影Passならtrue</param>
	/// <param name="cascade">影Passの距離段</param>
	/// <returns>固定Buffer内の可視範囲</returns>
	const std::vector<InstanceDrawRange> &Ranges(bool shadow, UINT cascade = 0) const;
	/// <summary>
	/// Instancing無効時にも同じ可視判定を使う。
	/// </summary>
	/// <param name="index">固定Bufferの個体Index</param>
	/// <param name="shadow">影Passならtrue</param>
	/// <param name="cascade">影Passの距離段</param>
	/// <returns>未準備または可視ならtrue</returns>
	bool Contains(size_t index, bool shadow, UINT cascade = 0) const;

private:
	/// <summary>
	/// 行VectorのClip条件からDirectXの六面を取り出す。
	/// </summary>
	/// <param name="matrix">視点と投影を合成した行列行列</param>
	/// <returns>内側を正とする六面</returns>
	static std::array<DirectX::XMFLOAT4, 6> Planes(const DirectX::XMMATRIX &matrix);
	/// <summary>
	/// 境界箱全体が同じ面の外にある場合だけ除外する。
	/// </summary>
	/// <param name="bounds">Worldの境界</param>
	/// <param name="planes">Clip空間の六面</param>
	/// <returns>境界が範囲へ触れる可能性があればtrue</returns>
	static bool Intersects(const VisibilityBounds &bounds, const std::array<DirectX::XMFLOAT4, 6> &planes);
	/// <summary>
	/// 次の可視Indexを直前の範囲へ結合する。
	/// </summary>
	/// <param name="ranges">連続する範囲</param>
	/// <param name="index">追加する固定BufferのIndex</param>
	/// <param name="depth">PassのClip深度</param>
	static void Append(std::vector<InstanceDrawRange> &ranges, UINT index, float depth);

	// GPUへ送った固定Worldに対応する境界を保持する。
	std::vector<VisibilityBounds> m_bounds;
	// Cameraの1bitと距離別の影3bitを保持する。
	std::vector<std::uint8_t> m_visible;
	// 固定Buffer内の各個体が表示を許可されているかを保持する。
	std::vector<std::uint8_t> m_enabled;
	// Camera用の可視範囲を保持する。
	std::vector<InstanceDrawRange> m_cameraRanges;
	// Light用の可視範囲を保持する。
	std::array<std::vector<InstanceDrawRange>, DirectionalShadowCascadeCount> m_shadowRanges;

};
