#include "pch.h"
#include "ExportSupport.h"

/// <summary>
/// 汎用の項目を既存のImGuiへ渡す。内容の意味や保存先は呼出し側が管理する。
/// </summary>
/// <param name="coreHandle">描画するCore</param>
/// <param name="titleUtf8">パネル名</param>
/// <param name="items">表示と入力を共有する項目</param>
/// <param name="count">項目数</param>
/// <param name="outCapturesInput">UIが入力を使用中か</param>
/// <returns>入力検証と描画の結果</returns>
CoreResult CORE_CALL Core_DrawToolPanel(CoreHandle coreHandle, const char *titleUtf8, CoreToolUiItem *items,
										uint32_t count, int32_t *outCapturesInput) {

	if (!titleUtf8 || !items || !outCapturesInput || count > 512) {

		SetLastError("調整パネルの名前・項目・出力先と項目数を確認してください。");
		return CoreResult_InvalidArgument;

	}
	return InvokeCore(coreHandle, [&](CoreRuntime &core) {
		if (!core.IsToolUiFrameOpen() || !ImGui::GetCurrentContext()) {

			throw std::logic_error("調整パネルはImGuiを有効にしたCore.Updateの後、EndFrameより前に描画してください。");

		}
		if (count == 0) {

			core.SetToolUiCapture(false);
			*outCapturesInput = 0;
			return;

		}
		for (uint32_t index = 0; index < count; ++index) {

			const auto &item = items[index];
			if (!item.labelUtf8 || item.kind > 5 || !std::isfinite(item.value) || !std::isfinite(item.step) ||
				item.step < 0 || (item.kind == 4 && !item.choicesUtf8)) {

				throw std::invalid_argument("調整パネルの項目に無効な値があります。");

			}

		}
		// Endは折り畳まれた場合も必ず呼び、既存の診断画面と同じFrameで完結させる。
		ImGui::SetNextWindowSize(ImVec2(420, 650), ImGuiCond_FirstUseEver);
		ImGui::SetNextWindowPos(ImVec2(std::max(8.0f, ImGui::GetIO().DisplaySize.x - 428.0f), 8),
								ImGuiCond_FirstUseEver);
		const bool expanded = ImGui::Begin(titleUtf8);
		for (uint32_t index = 0; index < count; ++index) {

			auto &item = items[index];
			item.changed = 0;
			if (!expanded) {

				continue;

			}
			ImGui::PushID(static_cast<int>(index));
			ImGui::BeginDisabled(item.enabled == 0);
			bool changed = false;
			if (item.kind == 2 || item.kind == 4 || item.kind == 5) {

				ImGui::TextWrapped("%s", item.labelUtf8);
				ImGui::SetNextItemWidth(-1);

			}
			const double previousValue = item.value;
			switch (item.kind) {

			case 0:
				ImGui::TextWrapped("%s", item.labelUtf8);
				break;
			case 1:
				changed = ImGui::Button(item.labelUtf8);
				break;
			case 2:
				changed = ImGui::InputDouble("##Value", &item.value, item.step, item.step * 10, "%.4f");
				break;
			case 3: {

				bool value = item.value != 0;
				changed = ImGui::Checkbox(item.labelUtf8, &value);
				item.value = value ? 1 : 0;
				break;

			}
			case 4: {

				int selected = static_cast<int>(std::clamp(item.value, 0.0, 10000.0));
				changed = ImGui::Combo("##Choice", &selected, item.choicesUtf8);
				item.value = selected;
				break;

			}

			case 5:
				changed = ImGui::DragScalar("##Value", ImGuiDataType_Double, &item.value, static_cast<float>(item.step), nullptr, nullptr, "%.4f");
				break;

			}
			// 数値入力の途中で非有限値になっても、呼出し側の設定へ流さない。
			if (!std::isfinite(item.value)) {

				item.value = previousValue;
				changed = false;

			}
			item.changed = changed ? 1 : 0;
			ImGui::EndDisabled();
			ImGui::PopID();

		}
		ImGui::End();
		const auto &io = ImGui::GetIO();
		*outCapturesInput = io.WantCaptureMouse || io.WantCaptureKeyboard ? 1 : 0;
		core.SetToolUiCapture(*outCapturesInput != 0);

	});

}

/// <summary>
/// 時刻の目盛を、表示倍率に応じて読みやすい間隔にする。
/// </summary>
/// <param name="visibleSeconds">画面内の秒数</param>
/// <param name="width">目盛を表示する幅</param>
/// <returns>目盛の間隔（秒）</returns>
static float TimelineTickInterval(float visibleSeconds, float width) {

	const float minimum = visibleSeconds * 62.0f / width;
	const float unit = std::pow(10.0f, std::floor(std::log10(minimum)));
	const float steps = minimum / unit;
	return unit * (steps <= 1.0f ? 1.0f : steps <= 2.0f ? 2.0f : steps <= 5.0f ? 5.0f : 10.0f);

}

/// <summary>
/// ImGui上で演出と攻撃のキーを同じ時間軸で操作できるようにする。
/// </summary>
/// <param name="coreHandle">描画するCore</param>
/// <param name="idUtf8">開いている文書の識別子</param>
/// <param name="rowLabels">表示する行の名前</param>
/// <param name="rowCount">行の数</param>
/// <param name="keys">行に表示するキー</param>
/// <param name="keyCount">キーの数</param>
/// <param name="view">時間軸の表示状態と今回の操作</param>
/// <returns>描画結果</returns>
CoreResult CORE_CALL Core_DrawToolTimeline(CoreHandle coreHandle, const char *idUtf8, const char *const *rowLabels,
	uint32_t rowCount, const CoreToolTimelineKey *keys, uint32_t keyCount, CoreToolTimelineView *view) {

	if (!idUtf8 || !rowLabels || !keys || !view || rowCount == 0 || view->duration <= 0.0f ||
		!std::isfinite(view->duration) || !std::isfinite(view->viewLength) || !std::isfinite(view->viewStart)) {

		SetLastError("時間軸の描画範囲とトラックを確認してください。");
		return CoreResult_InvalidArgument;

	}
	return InvokeCore(coreHandle, [&](CoreRuntime &core) {

		if (!core.IsToolUiFrameOpen() || !ImGui::GetCurrentContext()) {

			throw std::logic_error("時間軸はImGuiの描画Frame内に表示してください。");

		}
		auto &io = ImGui::GetIO();
		const float height = std::min(284.0f, io.DisplaySize.y * 0.38f);
		const float inspector = io.DisplaySize.x >= 960.0f ? 428.0f : 8.0f;
		ImGui::SetNextWindowPos(ImVec2(8.0f, io.DisplaySize.y - height - 8.0f));
		ImGui::SetNextWindowSize(ImVec2(io.DisplaySize.x - inspector - 16.0f, height));
		view->action = 0;
		if (!ImGui::Begin("タイムライン###EditorTimeline", nullptr,
			ImGuiWindowFlags_NoResize | ImGuiWindowFlags_NoMove | ImGuiWindowFlags_NoCollapse)) {

			ImGui::End();
			return;

		}
		ImGui::PushID(idUtf8);
		ImGui::Text("%.3f / %.3f 秒   Ctrl+ホイール：拡大縮小   中ドラッグ：横移動", view->time, view->duration);
		constexpr float RowHeight = 25.0f;
		constexpr float HeaderHeight = 24.0f;
		constexpr float LabelWidth = 138.0f;
		const bool showCanvas = ImGui::BeginChild("##Tracks", ImVec2(0, 0), ImGuiChildFlags_None,
			io.KeyCtrl ? ImGuiWindowFlags_NoScrollWithMouse : ImGuiWindowFlags_None);
		const ImVec2 origin = ImGui::GetCursorScreenPos();
		const float totalWidth = ImGui::GetContentRegionAvail().x;
		const float width = totalWidth - LabelWidth;
		if (showCanvas && width > 20.0f) {

			const float minimumLength = std::min(view->duration, 0.20f);
			view->viewLength = std::clamp(view->viewLength, minimumLength, view->duration);
			view->viewStart = std::clamp(view->viewStart, 0.0f, view->duration - view->viewLength);
			const float x0 = origin.x + LabelWidth;
			const float bottom = origin.y + HeaderHeight + RowHeight * rowCount;
			const float rulerY = origin.y + ImGui::GetScrollY();
			ImGui::InvisibleButton("##TimeAxis", ImVec2(totalWidth, bottom - origin.y),
				ImGuiButtonFlags_MouseButtonLeft | ImGuiButtonFlags_MouseButtonMiddle);
			const ImVec2 mouse = io.MousePos;
			const bool hovered = ImGui::IsItemHovered() && mouse.x >= x0;
			const bool active = ImGui::IsItemActive();
			ImGuiStorage *storage = ImGui::GetStateStorage();
			const ImGuiID dragKeyId = ImGui::GetID("DragKey");
			const ImGuiID dragActionId = ImGui::GetID("DragAction");
			const ImGuiID dragStartId = ImGui::GetID("DragStart");
			const ImGuiID dragTimeId = ImGui::GetID("DragTime");
			const ImGuiID draggedId = ImGui::GetID("Dragged");

			// 拡大縮小はカーソルの下の時刻を基準にする。
			const float ratio = std::clamp((mouse.x - x0) / width, 0.0f, 1.0f);
			if (hovered && io.KeyCtrl && io.MouseWheel != 0.0f) {

				const float anchor = view->viewStart + ratio * view->viewLength;
				view->viewLength = std::clamp(view->viewLength * std::pow(0.78f, io.MouseWheel), minimumLength, view->duration);
				view->viewStart = anchor - ratio * view->viewLength;

			}
			if (active && ImGui::IsMouseDragging(ImGuiMouseButton_Middle)) {

				view->viewStart -= io.MouseDelta.x * view->viewLength / width;

			}
			view->viewStart = std::clamp(view->viewStart, 0.0f, view->duration - view->viewLength);
			const auto toX = [&](float seconds) { return x0 + width * (seconds - view->viewStart) / view->viewLength; };
			const float mouseTime = view->viewStart + ratio * view->viewLength;
			const auto snap = [&](float seconds) {

				const float step = view->snapSeconds;
				return std::clamp(step > 0.0f && !io.KeyAlt ? std::round(seconds / step) * step : seconds, 0.0f, view->duration);

			};
			int hit = -1;
			int hitAction = 3;
			const int row = mouse.y < rulerY + HeaderHeight ? -1 :
				static_cast<int>(std::floor((mouse.y - origin.y - HeaderHeight) / RowHeight));
			if (hovered && row >= 0) {

				// 区間では端付近を優先し、重なるキーは現在選択しているキーを先に拾う。
				float distance = 7.0f;
				for (uint32_t index = 0; index < keyCount; ++index) {

					const auto &key = keys[index];
					if (key.row != static_cast<uint32_t>(row)) {

						continue;

					}
					const float left = toX(key.start);
					const float right = toX(key.end);
					const bool span = right - left >= 12.0f;
					float edge = std::min(std::abs(mouse.x - left), std::abs(mouse.x - right));
					int action = 3;
					if (span && edge <= 4.0f) {

						action = std::abs(mouse.x - left) <= std::abs(mouse.x - right) ? 4 : 5;

					}
					else if (span && mouse.x > left && mouse.x < right) {

						edge = 5.0f;

					}
					if (edge < distance || (edge <= distance && view->selected == static_cast<int>(index))) {

						hit = static_cast<int>(index);
						hitAction = action;
						distance = edge;

					}

				}

			}
			if (hovered && ImGui::IsMouseClicked(ImGuiMouseButton_Left)) {

				storage->SetBool(draggedId, false);
				storage->SetInt(dragKeyId, hit);
				storage->SetInt(dragActionId, hitAction);
				storage->SetFloat(dragStartId, mouseTime);
				storage->SetFloat(dragTimeId, hit >= 0 && hitAction == 5 ? keys[hit].end : hit >= 0 ? keys[hit].start : mouseTime);
				view->action = hit >= 0 ? 2 : 1;
				view->key = hit;
				view->value = hit >= 0 ? keys[hit].start : snap(mouseTime);

			}
			if (active && ImGui::IsMouseClicked(ImGuiMouseButton_Middle)) {

				storage->SetBool(draggedId, false);

			}
			const int movingKey = storage->GetInt(dragKeyId, -1);
			const int movingAction = storage->GetInt(dragActionId, 3);
			if (active && ImGui::IsMouseDragging(ImGuiMouseButton_Left)) {

				storage->SetBool(draggedId, true);

			}
			const bool dragging = (active || ImGui::IsItemDeactivated()) && storage->GetBool(draggedId);
			const float movedTo = snap(storage->GetFloat(dragTimeId) + mouseTime - storage->GetFloat(dragStartId));
			if (dragging) {

				view->key = movingKey;
				view->value = movingKey >= 0 ? movedTo : snap(mouseTime);
				if (movingKey < 0 || ImGui::IsItemDeactivated()) {

					view->action = movingKey >= 0 ? movingAction : 1;

				}
				if (ImGui::IsItemDeactivated()) {

					storage->SetBool(draggedId, false);

				}

			}

			ImDrawList *draw = ImGui::GetWindowDrawList();
			draw->AddRectFilled(origin, ImVec2(origin.x + totalWidth, bottom), IM_COL32(32, 37, 47, 255));
			for (uint32_t index = 0; index < rowCount; ++index) {

				const float y = origin.y + HeaderHeight + RowHeight * index;
				if (index % 2 == 0) {

					draw->AddRectFilled(ImVec2(origin.x, y), ImVec2(origin.x + totalWidth, y + RowHeight), IM_COL32(42, 49, 62, 255));

				}
				draw->AddText(ImVec2(origin.x + 6.0f, y + 5.0f), IM_COL32(224, 230, 240, 255), rowLabels[index]);

			}
			draw->PushClipRect(ImVec2(x0, origin.y), ImVec2(x0 + width, bottom), true);
			const float tick = TimelineTickInterval(view->viewLength, width);
			for (float seconds = std::ceil(view->viewStart / tick) * tick; seconds <= view->viewStart + view->viewLength; seconds += tick) {

				const float x = toX(seconds);
				draw->AddLine(ImVec2(x, origin.y), ImVec2(x, bottom), IM_COL32(87, 98, 116, 150));

			}
			for (uint32_t index = 0; index < keyCount; ++index) {

				const auto &key = keys[index];
				const bool moving = dragging && movingKey == static_cast<int>(index);
				const float start = moving && movingAction != 5 ? movedTo : key.start;
				const float end = moving && movingAction == 5 ? movedTo
					: moving && movingAction == 3 ? movedTo + key.end - key.start : key.end;
				const float x = toX(start);
				const float y = origin.y + HeaderHeight + RowHeight * (key.row + 0.5f);
				const ImU32 color = moving || static_cast<int>(index) == view->selected ? IM_COL32(255, 192, 83, 255)
					: key.row % 2 == 0 ? IM_COL32(98, 185, 234, 255) : IM_COL32(133, 208, 181, 255);
				if (key.end > key.start && toX(end) > x + 7.0f) {

					draw->AddRectFilled(ImVec2(x, y - 8.0f), ImVec2(toX(end), y + 8.0f), color, 3.0f);
					draw->PushClipRect(ImVec2(x, y - 8.0f), ImVec2(toX(end) - 3.0f, y + 8.0f), true);
					draw->AddText(ImVec2(x + 4.0f, y - 7.0f), IM_COL32(21, 33, 42, 255), key.labelUtf8);
					draw->PopClipRect();

				}
				else {

					const ImVec2 diamond[] = { ImVec2(x, y - 6), ImVec2(x + 6, y), ImVec2(x, y + 6), ImVec2(x - 6, y) };
					draw->AddConvexPolyFilled(diamond, 4, color);

				}

			}
			draw->AddRectFilled(ImVec2(x0, rulerY), ImVec2(x0 + width, rulerY + HeaderHeight), IM_COL32(37, 47, 64, 255));
			for (float seconds = std::ceil(view->viewStart / tick) * tick; seconds <= view->viewStart + view->viewLength; seconds += tick) {

				const float x = toX(seconds);
				char label[32];
				std::snprintf(label, sizeof(label), tick < 0.1f ? "%.2f" : "%.1f", seconds);
				draw->AddText(ImVec2(x + 4.0f, rulerY + 3.0f), IM_COL32(193, 201, 215, 255), label);

			}
			const float cursor = toX(view->action == 1 ? view->value : view->time);
			draw->AddLine(ImVec2(cursor, origin.y), ImVec2(cursor, bottom), IM_COL32(255, 104, 111, 255), 2.0f);
			draw->PopClipRect();
			if (hit >= 0 && !dragging) {

				ImGui::SetTooltip("%s  %.3f 秒", keys[hit].labelUtf8, keys[hit].start);

			}

		}
		const bool captures = ImGui::IsWindowHovered() || ImGui::IsAnyItemActive();
		ImGui::EndChild();
		ImGui::PopID();
		ImGui::End();
		core.SetToolUiCapture(captures || io.WantCaptureMouse || io.WantCaptureKeyboard);

	});

}
