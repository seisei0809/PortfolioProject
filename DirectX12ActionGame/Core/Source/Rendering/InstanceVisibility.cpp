#include "pch.h"
#include "InstanceVisibility.h"

/// <summary>
/// 描画頂点の最小・最大からMesh全体を囲む。
/// </summary>
/// <param name="vertices">Import後の描画頂点</param>
/// <returns>頂点が空または不正な場合は未準備の境界</returns>
VisibilityBounds InstanceVisibility::Measure(const std::vector<Vertex> &vertices) {

	if (vertices.empty()) {

		return {};

	}
	const float limit = std::numeric_limits<float>::max();
	DirectX::XMFLOAT3 minimum{limit, limit, limit}, maximum{-limit, -limit, -limit};
	for (const auto &vertex : vertices) {

		for (const float value : vertex.position) {

			if (!std::isfinite(value)) {

				return {};

			}

		}
		minimum.x = std::min(minimum.x, vertex.position[0]);
		maximum.x = std::max(maximum.x, vertex.position[0]);
		minimum.y = std::min(minimum.y, vertex.position[1]);
		maximum.y = std::max(maximum.y, vertex.position[1]);
		minimum.z = std::min(minimum.z, vertex.position[2]);
		maximum.z = std::max(maximum.z, vertex.position[2]);

	}
	return {

	    {minimum.x * 0.5f + maximum.x * 0.5f, minimum.y * 0.5f + maximum.y * 0.5f, minimum.z * 0.5f + maximum.z * 0.5f},
	    {maximum.x * 0.5f - minimum.x * 0.5f, maximum.y * 0.5f - minimum.y * 0.5f, maximum.z * 0.5f - minimum.z * 0.5f},
	    true};

}

/// <summary>
/// 非一様Scaleや回転も含む固定Worldの境界を作る。
/// </summary>
/// <param name="bounds">Meshの境界</param>
/// <param name="instances">固定Bufferへ送る個体一覧</param>
/// <param name="enabled">個体ごとの表示状態</param>
void InstanceVisibility::Prepare(const VisibilityBounds &bounds, const std::vector<InstanceData> &instances,
                                 const std::vector<std::uint8_t> &enabled) {

	m_bounds.clear();
	m_visible.clear();
	m_enabled = enabled;
	if (m_enabled.size() != instances.size()) {

		throw std::invalid_argument("インスタンスごとに表示フラグを一つ指定してください。");

	}
	m_cameraRanges.clear();
	for (auto &ranges : m_shadowRanges) {

		ranges.clear();

	}
	if (!bounds.valid) {

		return;

	}
	m_bounds.reserve(instances.size());
	for (const auto &instance : instances) {

		VisibilityBounds world{};
		const auto &m = instance.world;
		DirectX::XMStoreFloat3(&world.center, DirectX::XMVector3TransformCoord(DirectX::XMLoadFloat3(&bounds.center),
		                                                                       DirectX::XMLoadFloat4x4(&m)));
		world.extents = {std::abs(m._11) * bounds.extents.x + std::abs(m._21) * bounds.extents.y +
		                     std::abs(m._31) * bounds.extents.z,
		                 std::abs(m._12) * bounds.extents.x + std::abs(m._22) * bounds.extents.y +
		                     std::abs(m._32) * bounds.extents.z,
		                 std::abs(m._13) * bounds.extents.x + std::abs(m._23) * bounds.extents.y +
		                     std::abs(m._33) * bounds.extents.z};
		// 有限の入力同士でも乗算が範囲を超えたら、誤除外せず従来描画へ戻す。
		if (!std::isfinite(world.center.x) || !std::isfinite(world.center.y) || !std::isfinite(world.center.z) ||
		    !std::isfinite(world.extents.x) || !std::isfinite(world.extents.y) || !std::isfinite(world.extents.z)) {

			m_bounds.clear();
			return;

		}
		world.valid = true;
		m_bounds.push_back(world);

	}
	m_visible.resize(m_bounds.size(), 15);

}

/// <summary>
/// 次のCameraとLightの分類で使う個体の表示状態を更新する。
/// </summary>
/// <param name="index">固定Buffer内のIndex</param>
/// <param name="enabled">表示する場合はtrue</param>
void InstanceVisibility::SetEnabled(size_t index, bool enabled) {

	m_enabled.at(index) = enabled ? 1 : 0;

}

/// <summary>
/// 透視・正射影を同じClip条件で分類し、各Passの連続範囲を作る。
/// </summary>
/// <param name="camera">Cameraの視点と投影を合成した行列</param>
/// <param name="light">距離別のLight 視点と投影を合成した行列</param>
void InstanceVisibility::Update(const DirectX::XMMATRIX &camera,
                                const std::array<DirectX::XMMATRIX, DirectionalShadowCascadeCount> &light) {

	const auto cameraPlanes = Planes(camera);
	m_cameraRanges.clear();
	for (auto &ranges : m_shadowRanges) {

		ranges.clear();

	}
	for (UINT index = 0; index < m_bounds.size(); ++index) {

		const bool visible = m_enabled[index] && Intersects(m_bounds[index], cameraPlanes);
		m_visible[index] = visible ? 1 : 0;
		if (visible) {

			const auto center = DirectX::XMLoadFloat3(&m_bounds[index].center);
			Append(m_cameraRanges, index, DirectX::XMVectorGetZ(DirectX::XMVector3TransformCoord(center, camera)));

		}

	}
	// 近景へ影を落とさない遠景の木は、近景Sliceには提出しない。
	for (UINT cascade = 0; cascade < DirectionalShadowCascadeCount; ++cascade) {

		const auto planes = Planes(light[cascade]);
		for (UINT index = 0; index < m_bounds.size(); ++index) {

			if (m_enabled[index] && Intersects(m_bounds[index], planes)) {

				m_visible[index] |= static_cast<std::uint8_t>(2u << cascade);
				const auto center = DirectX::XMLoadFloat3(&m_bounds[index].center);
				Append(m_shadowRanges[cascade], index,
				       DirectX::XMVectorGetZ(DirectX::XMVector3TransformCoord(center, light[cascade])));

			}

		}

	}
	const auto nearer = [](const InstanceDrawRange &left, const InstanceDrawRange &right) {

		return left.depth != right.depth ? left.depth < right.depth : left.first < right.first;

	};
	std::sort(m_cameraRanges.begin(), m_cameraRanges.end(), nearer);
	for (auto &ranges : m_shadowRanges) {

		std::sort(ranges.begin(), ranges.end(), nearer);

	}

}

/// <summary>
/// 固定Bufferと同じ個体の境界があるかを返す。
/// </summary>
/// <returns>境界があればtrue</returns>
bool InstanceVisibility::IsPrepared() const {

	return !m_bounds.empty();

}

/// <summary>
/// 指定Passの固定Buffer内の範囲を返す。
/// </summary>
/// <param name="shadow">影Passかどうか</param>
/// <param name="cascade">影Passの距離段</param>
/// <returns>近い深度から並べた固定Buffer内の連続範囲</returns>
const std::vector<InstanceDrawRange> &InstanceVisibility::Ranges(bool shadow, UINT cascade) const {

	return shadow ? m_shadowRanges.at(cascade) : m_cameraRanges;

}

/// <summary>
/// 個別描画でもCameraとLightの分類結果を共有する。
/// </summary>
/// <param name="index">個体Index</param>
/// <param name="shadow">影Passかどうか</param>
/// <param name="cascade">影Passの距離段</param>
/// <returns>描画対象ならtrue</returns>
bool InstanceVisibility::Contains(size_t index, bool shadow, UINT cascade) const {

	return !IsPrepared() || (m_visible.at(index) & (shadow ? (2u << cascade) : 1u)) != 0;

}

/// <summary>
/// DirectXの-x〜w・-y〜w・0〜z〜wの六条件をWorldの面へ戻す。
/// </summary>
/// <param name="matrix">視点と投影を合成した行列</param>
/// <returns>内側を正とする六面</returns>
std::array<DirectX::XMFLOAT4, 6> InstanceVisibility::Planes(const DirectX::XMMATRIX &matrix) {

	using namespace DirectX;
	const auto columns = XMMatrixTranspose(matrix);
	const XMVECTOR planes[] = {columns.r[3] + columns.r[0],
	                           columns.r[3] - columns.r[0],
	                           columns.r[3] + columns.r[1],
	                           columns.r[3] - columns.r[1],
	                           columns.r[2],
	                           columns.r[3] - columns.r[2]};
	std::array<XMFLOAT4, 6> result{};
	for (size_t index = 0; index < result.size(); ++index) {

		XMStoreFloat4(&result[index], planes[index]);

	}
	return result;

}

/// <summary>
/// 箱の支持点が面の外にある場合だけ安全に除外する。
/// </summary>
/// <param name="bounds">World境界</param>
/// <param name="planes">六面</param>
/// <returns>一部でも見える可能性があればtrue</returns>
bool InstanceVisibility::Intersects(const VisibilityBounds &bounds, const std::array<DirectX::XMFLOAT4, 6> &planes) {

	for (const auto &p : planes) {

		const float radius =
		    std::abs(p.x) * bounds.extents.x + std::abs(p.y) * bounds.extents.y + std::abs(p.z) * bounds.extents.z;
		const float distance = p.x * bounds.center.x + p.y * bounds.center.y + p.z * bounds.center.z + p.w;
		// 境界上の丸め誤差で出入りしないよう、Worldの各軸へ微小な余裕を足す。
		const float tolerance = 0.0001f * (std::abs(p.x) + std::abs(p.y) + std::abs(p.z));
		if (distance + radius < -tolerance) {

			return false;

		}

	}
	return true;

}

/// <summary>
/// 同じ固定Bufferで隣接する可視個体のDrawをまとめる。
/// </summary>
/// <param name="ranges">蓄積先</param>
/// <param name="index">次の可視Index</param>
/// <param name="depth">Pass内の深度</param>
void InstanceVisibility::Append(std::vector<InstanceDrawRange> &ranges, UINT index, float depth) {

	if (!ranges.empty() && ranges.back().first + ranges.back().count == index) {

		++ranges.back().count;
		ranges.back().depth = std::min(ranges.back().depth, depth);

	} else {

		ranges.push_back({index, 1, depth});

	}

}
