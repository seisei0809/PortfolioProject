#pragma once

/// <summary>
/// 要素の実行時IDを返す。要素そのものか、要素を所有するPointerのどちらでも読める。
/// </summary>
/// <param name="entry">要素</param>
/// <returns>実行時ID</returns>
template <class Entry> std::uint64_t RuntimeIdOf(const Entry &entry) {

	if constexpr (requires { entry->id; }) {

		return entry->id;

	} else {

		return entry.id;

	}

}

/// <summary>
/// 実行時IDが一致する要素の位置を返す。無ければ「（名前）のリソースが見つかりません。」の例外にする。
/// C APIから渡されたIDの表は、追加・削除の順を保つ配列で持ち、この関数で探す。
/// </summary>
/// <param name="entries">探す表</param>
/// <param name="id">実行時ID</param>
/// <param name="resourceName">例外に表示するリソースの名前</param>
/// <returns>見つかった要素の位置</returns>
template <class Container> auto FindRuntimeEntry(Container &entries, std::uint64_t id, const char *resourceName) {

	const auto iterator =
	    std::find_if(entries.begin(), entries.end(), [id](const auto &entry) { return RuntimeIdOf(entry) == id; });
	if (iterator == entries.end()) {

		throw std::runtime_error(std::string(resourceName) + "のリソースが見つかりません。");

	}
	return iterator;

}
