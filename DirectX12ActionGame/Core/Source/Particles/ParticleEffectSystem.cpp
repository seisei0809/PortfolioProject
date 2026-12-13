#include "pch.h"

#include "ParticleEffectSystem.h"
#include "ParticleMath.h"

using namespace ParticleMath;

/// <summary>
/// 対象を再生する。
/// </summary>
/// <param name="effectName">対象を識別するeffect名</param>
/// <param name="position">対象のPosition</param>
/// <returns>再生したParticle Effect InstanceのIDを返す。</returns>
int ParticleEffectManager::Play(const std::string &effectName, const DirectX::XMFLOAT3 &position) {

	m_instances.erase(std::remove_if(m_instances.begin(), m_instances.end(),
	                                 [](const ParticleEffectInstance &instance) {

		                                 return !instance.active;

	                                 }),
	                  m_instances.end());

	const auto definitionIterator = m_definitionIndices.find(effectName);
	if (definitionIterator == m_definitionIndices.end()) {

		return -1;

	}

	UINT activeInstanceCount = 0;
	for (const ParticleEffectInstance &instance : m_instances) {

		if (instance.active) {

			++activeInstanceCount;

		}

	}

	if (activeInstanceCount >= m_maximumInstances) {

		return -1;

	}

	const ParticleEffectDefinition &definition = m_definitions[definitionIterator->second];
	if (definition.states.empty()) {

		return -1;

	}

	ParticleEffectInstance instance{};
	instance.handle = m_nextHandle++;
	instance.definition = &definition;
	instance.active = true;
	instance.position = position;
	instance.particles.resize(std::min(definition.emitter.count, m_maximumParticlesPerInstance));

	const DirectX::XMFLOAT3 startPosition = AddFloat3(instance.position, definition.states[0].params.localPosition);
	for (UINT particleIndex = 0; particleIndex < static_cast<UINT>(instance.particles.size()); ++particleIndex) {

		ParticleUnit &particle = instance.particles[particleIndex];
		particle.index = particleIndex;
		particle.phase =
		    definition.emitter.phaseSpread
		        ? static_cast<float>(particleIndex) / static_cast<float>(instance.particles.size()) * DirectX::XM_2PI
		        : 0.0f;
		particle.scatterDirection = MakeScatterDirection(particle.phase);
		particle.baseColor = definition.render.color;
		particle.position = startPosition;
		particle.stateStartPosition = startPosition;
		// Rateの場合、粒は最初から存在せず、毎秒rate個ずつ湧く
		particle.alive = definition.emitter.spawnMode == ParticleSpawnMode::Burst;
		for (DirectX::XMFLOAT3 &trailPosition : particle.trailPositions) {

			trailPosition = startPosition;

		}

	}

	EnterState(instance, 0);
	UpdateInstanceParticles(instance, 0.0f);
	UpdateTrail(instance);

	const int handle = instance.handle;
	m_instances.push_back(std::move(instance));
	return handle;

}

/// <summary>
/// Assetを再生する。
/// </summary>
/// <param name="effectAssetPath">Particle Effect AssetのPath</param>
/// <param name="position">対象のPosition</param>
/// <returns>再生したParticle Effect InstanceのIDを返す。</returns>
int ParticleEffectManager::PlayAsset(const std::filesystem::path &effectAssetPath, const DirectX::XMFLOAT3 &position) {

	return Play(LoadDefinitionAsset(effectAssetPath), position);

}

/// <summary>
/// 対象を停止する。
/// </summary>
/// <param name="handle">操作対象ResourceのHandle</param>
void ParticleEffectManager::Stop(int handle) {

	for (ParticleEffectInstance &instance : m_instances) {

		if (instance.handle == handle) {

			instance.active = false;
			return;

		}

	}

}

/// <summary>
/// Instance位置からの広がりと粒の大きさへ掛ける倍率を設定する。
/// </summary>
/// <param name="handle">操作対象ResourceのHandle</param>
/// <param name="scale">倍率</param>
void ParticleEffectManager::SetScale(int handle, float scale) {

	for (ParticleEffectInstance &instance : m_instances) {

		if (instance.handle == handle && instance.active) {

			instance.scale = scale;
			return;

		}

	}

}

/// <summary>
/// Instance位置を中心に本体とTrailを回転する角度を設定する。
/// </summary>
/// <param name="handle">操作対象ResourceのHandle</param>
/// <param name="rotation">X・Y・ZのEuler角、度</param>
void ParticleEffectManager::SetRotation(int handle, const DirectX::XMFLOAT3 &rotation) {

	for (ParticleEffectInstance &instance : m_instances) {

		if (instance.handle == handle && instance.active) {

			// 各粒のSimulation位置を変更せず、描画へ渡す時に同じQuaternionを使う。
			DirectX::XMStoreFloat4(&instance.rotation,
			                       DirectX::XMQuaternionRotationRollPitchYaw(DirectX::XMConvertToRadians(rotation.x),
			                                                                 DirectX::XMConvertToRadians(rotation.y),
			                                                                 DirectX::XMConvertToRadians(rotation.z)));
			return;

		}

	}

}

/// <summary>
/// Instance単位の時間倍率を設定する。
/// </summary>
/// <param name="handle">操作対象ResourceのHandle</param>
/// <param name="timeScale">時間倍率（0で停止）</param>
void ParticleEffectManager::SetTimeScale(int handle, float timeScale) {

	for (ParticleEffectInstance &instance : m_instances) {

		if (instance.handle == handle && instance.active) {

			instance.timeScale = timeScale;
			return;

		}

	}

}

/// <summary>
/// 再生中の粒の発生位置を動かす。
/// </summary>
/// <param name="handle">操作対象ResourceのHandle</param>
/// <param name="position">対象のPosition</param>
void ParticleEffectManager::SetPosition(int handle, const DirectX::XMFLOAT3 &position) {

	for (ParticleEffectInstance &instance : m_instances) {

		if (instance.handle == handle && instance.active) {

			instance.position = position;
			return;

		}

	}
	throw std::runtime_error("パーティクルエフェクトの再生インスタンスが見つかりません。");

}

/// <summary>
/// 名前付きの合図を立てる・下ろす。合図を待つ状態の切り替えに使う。
/// </summary>
/// <param name="handle">操作対象ResourceのHandle</param>
/// <param name="flagName">Particle State Machineへ渡すFlag名</param>
/// <param name="value">Particle Flagへ設定するbool値</param>
void ParticleEffectManager::SetFlag(int handle, const std::string &flagName, bool value) {

	for (ParticleEffectInstance &instance : m_instances) {

		if (instance.handle == handle && instance.active) {

			instance.flags[flagName] = value;
			return;

		}

	}

}

/// <summary>
/// Playingかどうかを確認する。
/// </summary>
/// <param name="handle">操作対象ResourceのHandle</param>
/// <returns>条件を満たす場合はtrueを返す。</returns>
bool ParticleEffectManager::IsPlaying(int handle) const {

	for (const ParticleEffectInstance &instance : m_instances) {

		if (instance.handle == handle && instance.active) {

			return true;

		}

	}

	return false;

}

/// <summary>
/// 1Frame分の状態を更新する。
/// </summary>
/// <param name="deltaSeconds">前Frameからの経過秒数</param>
void ParticleEffectManager::Update(float deltaSeconds) {

	m_drawParticles.clear();

	for (ParticleEffectInstance &instance : m_instances) {

		if (!instance.active) {

			continue;

		}

		// Instance単位の時間倍率を掛けた経過秒数で、全Timerと粒の年齢を進める。
		UpdateInstance(instance, deltaSeconds * instance.timeScale);
		if (instance.active) {

			AppendDrawParticles(instance);

		}

	}

}

/// <summary>
/// 今のFrameに描く粒の一覧を返す。
/// </summary>
/// <returns>取得したDraw Particlesを返す。</returns>
const std::vector<ParticleDrawData> &ParticleEffectManager::GetDrawParticles() const {

	return m_drawParticles;

}

/// <summary>
/// 同時に再生できる効果の数と、1つの効果が持てる粒の数を設定する。効果を読み込む前に呼ぶ。
/// </summary>
/// <param name="maximumInstances">同時に再生できる効果の数</param>
/// <param name="maximumParticlesPerInstance">1つの効果が持てる粒の数</param>
void ParticleEffectManager::Configure(UINT maximumInstances, UINT maximumParticlesPerInstance) {

	m_maximumInstances = maximumInstances;
	m_maximumParticlesPerInstance = maximumParticlesPerInstance;

}
