#pragma once

// 1回の描画で書く色の最大の枚数。
inline constexpr UINT MaxRenderTargetCount = 4;

/// <summary>
/// 描画先の色の枚数・形式と深度の形式。Pipeline Stateは描く先の形に合わせて作る必要があるので、描画先から作って渡す。
/// </summary>
struct RenderTargetLayout {

	// 色の枚数。
	UINT colorCount = 1;
	// 色の形式。colorCount以降はDXGI_FORMAT_UNKNOWN。
	std::array<DXGI_FORMAT, MaxRenderTargetCount> colorFormats = {DXGI_FORMAT_UNKNOWN, DXGI_FORMAT_UNKNOWN,
	                                                              DXGI_FORMAT_UNKNOWN, DXGI_FORMAT_UNKNOWN};
	// 深度の形式。DXGI_FORMAT_UNKNOWNなら深度を持たない。
	DXGI_FORMAT depthFormat = DXGI_FORMAT_UNKNOWN;

	/// <summary>
	/// 同じ形かを比べる。
	/// </summary>
	/// <param name="other">比べる相手</param>
	/// <returns>同じならtrue</returns>
	bool operator==(const RenderTargetLayout &other) const = default;
	/// <summary>
	/// Pipeline StateのCacheの鍵にする文字列を返す。
	/// </summary>
	/// <returns>形を表す文字列</returns>
	[[nodiscard]] std::string Key() const {

		std::string key = "t";
		for (UINT index = 0; index < colorCount; ++index) {

			key += std::to_string(static_cast<int>(colorFormats[index])) + ",";

		}
		return key + "d" + std::to_string(static_cast<int>(depthFormat));

	}

};

/// <summary>
/// ステンシルの比較と書き込みの設定。表と裏で同じ設定を使う。
/// </summary>
struct StencilSettings {

	// ステンシルを使うか。
	bool enabled = false;
	// 比べる・書く値。
	std::uint8_t reference = 0;
	// 比べる時に掛けるビット。
	std::uint8_t readMask = 0xFF;
	// 書く時に掛けるビット。
	std::uint8_t writeMask = 0xFF;
	// 比較の方法。
	D3D12_COMPARISON_FUNC compare = D3D12_COMPARISON_FUNC_ALWAYS;
	// 比較と深度テストに通った時の書き換え。
	D3D12_STENCIL_OP pass = D3D12_STENCIL_OP_KEEP;
	// 比較に落ちた時の書き換え。
	D3D12_STENCIL_OP fail = D3D12_STENCIL_OP_KEEP;
	// 比較に通り、深度テストに落ちた時の書き換え。
	D3D12_STENCIL_OP depthFail = D3D12_STENCIL_OP_KEEP;

	/// <summary>
	/// 同じ設定かを比べる。
	/// </summary>
	/// <param name="other">比べる相手</param>
	/// <returns>同じならtrue</returns>
	bool operator==(const StencilSettings &other) const = default;
	/// <summary>
	/// Pipeline StateのCacheの鍵にする文字列を返す。参照値は描く時に渡すので含めない。
	/// </summary>
	/// <returns>設定を表す文字列</returns>
	[[nodiscard]] std::string Key() const {

		if (!enabled) {

			return "s0";

		}
		return "s" + std::to_string(readMask) + "," + std::to_string(writeMask) + "," +
		       std::to_string(static_cast<int>(compare)) + "," + std::to_string(static_cast<int>(pass)) + "," +
		       std::to_string(static_cast<int>(fail)) + "," + std::to_string(static_cast<int>(depthFail));

	}

};

/// <summary>
/// 標準のPipeline Stateから変える所（描画先の形・ステンシル・頂点シェーダー）。
/// </summary>
struct PipelineVariant {

	// 描画先の形。
	RenderTargetLayout target;
	// ステンシルの設定。
	StencilSettings stencil;
	// 差し替える頂点シェーダーの先頭。nullなら標準。呼出し側が所有する。
	const std::uint8_t *vertexShaderData = nullptr;
	// 差し替える頂点シェーダーのバイト数。
	size_t vertexShaderSize = 0;

};
