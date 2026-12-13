#pragma once

#include "ModelTypes.h"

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
	/// 揺れ物とModelの当たり判定を物理世界へ作る。
	/// </summary>
	void InitializeModelPhysics();
	/// <summary>
	/// このRendererが作った揺れ物の物体とJointを捨てる。Gameの物体は残す。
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
	/// Model設定の揺れ物の鎖ごとに、骨の物体とJointを作る。
	/// </summary>
	void InitializeSwayChains();
	/// <summary>
	/// 物理の結果を、揺れ物の骨の姿勢へ戻す。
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
	/// Animationの姿勢を、揺れ物の根元の目標として物理へ渡す。
	/// </summary>
	void UpdateSwayKinematicTargets();

private:
	/// <summary>
	/// 接続済みのModel一覧を取得する。
	/// </summary>
	/// <returns>Rendererが所有するModel一覧</returns>
	std::vector<ModelInstance> &Models() const;
	/// <summary>
	/// Rootの速度の変化と逆向きの慣性を、揺れ物の各Boneの角速度へ足す。
	/// </summary>
	/// <param name="chain">揺れ物の列</param>
	/// <param name="chainSettings">列の慣性の強さ</param>
	/// <param name="rootVelocityChange">Rootの速度の変化</param>
	/// <param name="rootAngularVelocityChange">Rootの角速度の変化</param>
	void KickSwayChain(SwayChainRuntime &chain, const SwayChainSettings &chainSettings, DirectX::FXMVECTOR rootVelocityChange,
	                   DirectX::FXMVECTOR rootAngularVelocityChange);
	/// <summary>
	/// 揺れ物の1つの列の付け先・揺れるBoneの剛体とJointを作る。
	/// </summary>
	/// <param name="model">揺れ物を持つModel</param>
	/// <param name="chainSettings">列の設定</param>
	/// <param name="globalNodeTransforms">今の姿勢のNodeの全体Transform</param>
	/// <param name="swayColliderIds">Collider名ごとのビット</param>
	/// <param name="configuredSwayNodes">揺れ物に使ったNodeの印</param>
	void InitializeSwayChain(ModelInstance &model, const SwayChainSettings &chainSettings,
	                         const std::vector<DirectX::XMMATRIX> &globalNodeTransforms,
	                         const std::unordered_map<std::string, std::uint32_t> &swayColliderIds,
	                         std::vector<char> &configuredSwayNodes);
	/// <summary>
	/// 揺れ物が当たる頭と体のColliderを、動かすだけの剛体として作る。
	/// </summary>
	/// <param name="model">Colliderの設定を持つModel</param>
	/// <param name="globalNodeTransforms">今の姿勢のNodeの全体Transform</param>
	/// <param name="swayColliderIds">Collider名ごとのビット</param>
	void InitializeSwayColliders(ModelInstance &model, const std::vector<DirectX::XMMATRIX> &globalNodeTransforms,
	                             const std::unordered_map<std::string, std::uint32_t> &swayColliderIds);

	// 接続先のPhysicsを保持する。Rendererの終了前に全Bodyを解除する。
	PhysicsSystem *m_physicsSystem = nullptr;
	// RendererのModel一覧を参照する。vector自体の寿命はRendererより短くしない。
	std::vector<ModelInstance> *m_models = nullptr;
	// Swayを評価するかを保持する。
	bool m_enabled = false;
	// 補間に使うFrame秒数を保持する。
	float m_frameDeltaSeconds = 1.0f / 60.0f;

};
