#pragma once

#include "GameTypes.h"

class PhysicsSystem;

/// <summary>
/// Modelに付随するBodyとSwayの生成・更新・解除を所有し、描画からPhysicsの実行順を分離する。
/// </summary>
class ModelPhysics {
public:
	/// <summary>
	/// RendererのModel一覧とPhysicsの実行先を接続する。
	/// </summary>
	/// <param name="physics">Physics Resourceの生成・解放先</param>
	/// <param name="models">Rendererが寿命を所有するModel一覧</param>
	void Bind(PhysicsSystem &physics, std::vector<ModelInstance> &models);
	/// <summary>
	/// Swayを評価するかを設定する。Bodyの寿命は変更しない。
	/// </summary>
	/// <param name="enabled">評価を有効にする場合はtrue</param>
	void SetEnabled(bool enabled);
	/// <summary>
	/// Sway評価の有効状態を取得する。
	/// </summary>
	/// <returns>評価が有効ならtrue</returns>
	bool IsEnabled() const;
	/// <summary>
	/// Swayの表示補間に使うFrame間隔を設定する。
	/// </summary>
	/// <param name="seconds">検証・Clamp済みのFrame秒数</param>
	void SetFrameDelta(float seconds);
	/// <summary>
	/// Model Physicsを初期化する。
	/// </summary>
	void InitializeModelPhysics();
	/// <summary>
	/// Model Physicsを解放する。
	/// </summary>
	void ReleaseModelPhysics();
	/// <summary>
	/// Character Rootの位置・回転変化をSway Physics全体へ剛体的に適用し、
	/// 不安定な座標ずれを発生させず相対PoseとVelocityを維持する。
	/// </summary>
	/// <param name="model">更新対象Sway Model</param>
	/// <param name="newTransform">同期する新しいModel Root Transform</param>
	void RebaseSwayRootTransform(ModelInstance &model, const Transform &newTransform);
	/// <summary>
	/// Character Rootの加減速と旋回を安全に制限した角速度としてSway Boneへ戻す。
	/// </summary>
	/// <param name="deltaSeconds">前Frameからの経過秒数</param>
	void ApplySwayRootInertia(double deltaSeconds);
	/// <summary>
	/// Sway Chainsを初期化する。
	/// </summary>
	void InitializeSwayChains();
	/// <summary>
	/// Sway Chainsを更新する。
	/// </summary>
	void UpdateSwayChains();
	/// <summary>
	/// Animation Clipの不連続切替後にSway Physicsを新しいAnimation Poseへ再同期する。
	/// </summary>
	void ResetDiscontinuousSwayPoses();
	/// <summary>
	/// Attach Boneの前FrameからのModel空間の動きのうち、慣性として残さない分だけ揺れ物を剛体的に運ぶ。
	/// 攻撃などで頭が素早く動いても、揺れ物へ伝わる加速を一部に抑え、Joint Driveが急に引っ張られるのを防ぐ。
	/// </summary>
	/// <param name="chain">運ぶSway Chain</param>
	/// <param name="settings">Chainの物理設定</param>
	/// <param name="currentAttachModel">今FrameのAttach BoneのModel空間Matrix</param>
	/// <param name="modelWorld">ModelのWorld Matrix</param>
	void CarrySwayChainWithAttach(SwayChainRuntime &chain, const SwayChainSettings &settings,
	                              const DirectX::XMMATRIX &currentAttachModel, const DirectX::XMMATRIX &modelWorld);
	/// <summary>
	/// Sway Kinematic Targetsを更新する。
	/// </summary>
	void UpdateSwayKinematicTargets();

private:
	/// <summary>
	/// 接続済みのModel一覧を取得する。
	/// </summary>
	/// <returns>Rendererが所有するModel一覧</returns>
	std::vector<ModelInstance> &Models() const;

	// 接続先のPhysicsを保持する。Rendererの終了前に全Bodyを解除する。
	PhysicsSystem *m_physicsSystem = nullptr;
	// RendererのModel一覧を参照する。vector自体の寿命はRendererより短くしない。
	std::vector<ModelInstance> *m_models = nullptr;
	// Swayを評価するかを保持する。
	bool m_enabled = false;
	// 補間に使うFrame秒数を保持する。
	float m_frameDeltaSeconds = 1.0f / 60.0f;

};
