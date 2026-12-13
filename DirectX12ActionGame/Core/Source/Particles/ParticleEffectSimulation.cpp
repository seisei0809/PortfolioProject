#include "pch.h"

#include "ParticleEffectSystem.h"
#include "ParticleMath.h"

using namespace ParticleMath;

namespace {

// 長さの無いStateへ移る時に、位置をなじませる秒数。
constexpr float StateTransitionBlendSeconds = 0.2f;
// 球の上を回る動きで、上下の揺れを回転より遅くする倍率。
constexpr float SphereVerticalAngleScale = 0.7f;
// 球の上を回る動きで、上下の揺れの大きさを半径に対して決める倍率。
constexpr float SphereVerticalRadiusScale = 0.5f;
// 行き過ぎて戻るEaseの、行き過ぎる量。
constexpr float EaseOutBackOvershoot = 1.7f;

} // namespace

/// <summary>
/// Stateへ遷移し、必要なRuntime状態を設定する。
/// </summary>
/// <param name="instance">対象の再生中のエフェクト</param>
/// <param name="stateIndex">定義の中の状態の番号</param>
void ParticleEffectManager::EnterState(ParticleEffectInstance &instance, int stateIndex) {

	if (instance.definition == nullptr || stateIndex < 0 ||
	    stateIndex >= static_cast<int>(instance.definition->states.size())) {

		instance.active = false;
		return;

	}

	// 遷移元Stateのノイズ量を保存し、次のStateのノイズ量へなめらかにつなぐ
	instance.stateStartNoiseStrength = instance.definition->states[instance.currentStateIndex].params.noiseStrength;

	instance.currentStateIndex = stateIndex;
	instance.stateTime = 0.0f;

	for (ParticleUnit &particle : instance.particles) {

		particle.stateStartPosition = particle.position;

	}

}

/// <summary>
/// Effect定義からParticleの初期位置、速度、寿命、色などを生成する。
/// </summary>
/// <param name="instance">対象の再生中のエフェクト</param>
/// <param name="particle">更新対象Particle Instance</param>
void ParticleEffectManager::SpawnParticle(ParticleEffectInstance &instance, ParticleUnit &particle) const {

	particle.alive = true;
	particle.age = 0.0f;

	// Rate生成では、JSONで指定したphaseStepぶん湧くたびに位相を進める。
	// 角度差をEffectごとに変えると、螺旋の腕数や散らばり方を調整できる
	particle.phase = static_cast<float>(instance.spawnCounter) * instance.definition->emitter.phaseStep;
	particle.scatterDirection = MakeScatterDirection(particle.phase);
	++instance.spawnCounter;

	// 湧いた瞬間の位置を軌道上の開始点（age = 0）にする
	const ParticleEffectState &state = instance.definition->states[instance.currentStateIndex];
	particle.position = EvaluateParticlePosition(instance, particle, state);
	particle.stateStartPosition = particle.position;

	// 前の粒のTrailが残らないように、履歴を湧いた位置で埋める
	for (DirectX::XMFLOAT3 &trailPosition : particle.trailPositions) {

		trailPosition = particle.position;

	}

}

/// <summary>
/// 発生の間隔に従って、新しい粒を出す。
/// </summary>
/// <param name="instance">対象の再生中のエフェクト</param>
/// <param name="deltaSeconds">前Frameからの経過秒数</param>
void ParticleEffectManager::UpdateSpawn(ParticleEffectInstance &instance, float deltaSeconds) const {

	const ParticleEmitterSettings &emitter = instance.definition->emitter;
	if (emitter.spawnMode != ParticleSpawnMode::Rate || emitter.rate <= 0.0f) {

		return;

	}

	instance.spawnTimer += deltaSeconds;
	const float spawnInterval = 1.0f / emitter.rate;
	while (instance.spawnTimer >= spawnInterval) {

		instance.spawnTimer -= spawnInterval;

		// 死んでいる粒を1つ探して湧き直す。空きがなければ今回は湧かない
		for (ParticleUnit &particle : instance.particles) {

			if (!particle.alive) {

				SpawnParticle(instance, particle);
				break;

			}

		}

	}

}

/// <summary>
/// 1つの再生の状態を進め、時間か合図で次の状態へ移す。
/// </summary>
/// <param name="instance">対象の再生中のエフェクト</param>
/// <param name="deltaSeconds">前Frameからの経過秒数</param>
void ParticleEffectManager::UpdateInstance(ParticleEffectInstance &instance, float deltaSeconds) {

	if (instance.definition == nullptr || instance.definition->states.empty()) {

		instance.active = false;
		return;

	}

	instance.stateTime += deltaSeconds;
	instance.effectTime += deltaSeconds;
	instance.trailTimer += deltaSeconds;

	const ParticleEffectState &state = instance.definition->states[instance.currentStateIndex];
	for (const ParticleStateTransition &transition : state.transitions) {

		const auto flagIterator = instance.flags.find(transition.flagName);
		if (flagIterator != instance.flags.end() && flagIterator->second && transition.nextStateIndex >= 0) {

			EnterState(instance, transition.nextStateIndex);
			instance.flags[transition.flagName] = false;
			UpdateInstanceParticles(instance, 0.0f);
			return;

		}

	}

	// staggerを使うStateは、最後の粒が動き終わるまでStateを終わらせない
	const float staggerTotal =
	    instance.particles.empty() ? 0.0f : state.params.stagger * static_cast<float>(instance.particles.size() - 1);
	if (!state.loop && state.duration > 0.0f && instance.stateTime >= state.duration + staggerTotal) {

		if (state.nextStateIndex >= 0) {

			EnterState(instance, state.nextStateIndex);

		} else if (instance.definition->loop) {

			EnterState(instance, 0);

		} else {

			instance.active = false;
			return;

		}

	}

	UpdateSpawn(instance, deltaSeconds);
	UpdateInstanceParticles(instance, deltaSeconds);
	while (instance.trailTimer >= ParticleEffectTrailSampleInterval) {

		UpdateTrail(instance);
		instance.trailTimer -= ParticleEffectTrailSampleInterval;

	}

}

/// <summary>
/// 1つの再生の粒を動かし、寿命の尽きた粒を消す。
/// </summary>
/// <param name="instance">対象の再生中のエフェクト</param>
/// <param name="deltaSeconds">前Frameからの経過秒数</param>
void ParticleEffectManager::UpdateInstanceParticles(ParticleEffectInstance &instance, float deltaSeconds) {

	if (instance.definition == nullptr) {

		return;

	}

	const ParticleEmitterSettings &emitter = instance.definition->emitter;
	const ParticleEffectState &state = instance.definition->states[instance.currentStateIndex];
	for (ParticleUnit &particle : instance.particles) {

		if (!particle.alive) {

			continue;

		}

		// Rateの粒は自分の年齢を持ち、寿命が尽きたら消える
		if (emitter.spawnMode == ParticleSpawnMode::Rate) {

			particle.age += deltaSeconds;
			if (particle.age >= emitter.lifetime) {

				particle.alive = false;
				continue;

			}

		}

		particle.position = EvaluateParticlePosition(instance, particle, state);

	}

}

/// <summary>
/// 粒の尾に、今の位置を記録する。
/// </summary>
/// <param name="instance">対象の再生中のエフェクト</param>
void ParticleEffectManager::UpdateTrail(ParticleEffectInstance &instance) {

	for (ParticleUnit &particle : instance.particles) {

		if (!particle.alive) {

			continue;

		}

		for (UINT trailIndex = ParticleEffectTrailSampleCount - 1; trailIndex > 0; --trailIndex) {

			particle.trailPositions[trailIndex] = particle.trailPositions[trailIndex - 1];

		}

		particle.trailPositions[0] = particle.position;

	}

}

/// <summary>
/// 1つの再生の粒を、描く一覧へ加える。
/// </summary>
/// <param name="instance">対象の再生中のエフェクト</param>
void ParticleEffectManager::AppendDrawParticles(const ParticleEffectInstance &instance) {

	if (instance.definition == nullptr) {

		return;

	}

	const ParticleEmitterSettings &emitter = instance.definition->emitter;
	const ParticleEffectState &state = instance.definition->states[instance.currentStateIndex];
	// 次へ遷移せず再生を終えるStateだけ、終了までに本体とTrailをフェードする。
	// 循環するEffectや途中のStateには掛けず、溜め・再集合の明るさを保つ。
	const bool fadesOnFinish =
	    !instance.definition->loop && !state.loop && state.duration > 0.0f && state.nextStateIndex < 0;
	const DirectX::XMVECTOR origin = DirectX::XMLoadFloat3(&instance.position);
	const DirectX::XMVECTOR rotation = DirectX::XMLoadFloat4(&instance.rotation);
	const bool hasRotation = instance.rotation.x != 0.0f || instance.rotation.y != 0.0f ||
	                         instance.rotation.z != 0.0f || instance.rotation.w != 1.0f;
	for (const ParticleUnit &particle : instance.particles) {

		if (!particle.alive) {

			continue;

		}

		// 寿命持ちの粒は、消える瞬間にパッと消えないよう、寿命に向かって明るさを線形に落とす
		float lifeFade = 1.0f;
		if (emitter.spawnMode == ParticleSpawnMode::Rate && emitter.lifetime > 0.0f) {

			lifeFade = 1.0f - Clamp01(particle.age / emitter.lifetime);

		}
		if (fadesOnFinish) {

			// staggerで遅れて動く粒は、その粒自身の開始時刻からフェードを進める。
			const float particleStateTime =
			    instance.stateTime - state.params.stagger * static_cast<float>(particle.index);
			lifeFade *= 1.0f - Clamp01(particleStateTime / state.duration);

		}

		ParticleDrawData drawData;
		drawData.position = particle.position;
		drawData.baseColor = particle.baseColor;
		drawData.texture = instance.definition->render.texture;
		drawData.blend = instance.definition->render.blend;
		drawData.trailBlend = instance.definition->render.trailBlend;
		drawData.trailPositions = particle.trailPositions;
		// 角度を指定したInstanceだけ、本体と全Trailを同じ原点で回す。履歴へ累積しない。
		if (hasRotation) {

			DirectX::XMStoreFloat3(
			    &drawData.position,
			    DirectX::XMVectorAdd(
			        origin,
			        DirectX::XMVector3Rotate(
			            DirectX::XMVectorSubtract(DirectX::XMLoadFloat3(&particle.position), origin), rotation)));
			for (DirectX::XMFLOAT3 &sample : drawData.trailPositions) {

				DirectX::XMStoreFloat3(
				    &sample,
				    DirectX::XMVectorAdd(
				        origin, DirectX::XMVector3Rotate(
				                    DirectX::XMVectorSubtract(DirectX::XMLoadFloat3(&sample), origin), rotation)));

			}

		}
		drawData.headSize = instance.definition->render.headSize * instance.scale;
		drawData.headBrightness = instance.definition->render.headBrightness;
		drawData.opacity = lifeFade;
		drawData.trailEnabled = instance.definition->render.trailEnabled;
		drawData.trailRibbon = instance.definition->render.trailRibbon;
		drawData.trailSampleCount = instance.definition->render.trailSampleCount;
		drawData.trailSize = instance.definition->render.trailSize * instance.scale;
		drawData.trailBrightness = instance.definition->render.trailBrightness;
		m_drawParticles.push_back(drawData);

	}

}

/// <summary>
/// ParticleのSpawn状態と経過時間から現在World Positionを計算する。
/// </summary>
/// <param name="instance">対象の再生中のエフェクト</param>
/// <param name="particle">更新対象Particle Instance</param>
/// <param name="state">粒が今いるState</param>
/// <returns>粒のWorld位置</returns>
DirectX::XMFLOAT3 ParticleEffectManager::EvaluateParticlePosition(const ParticleEffectInstance &instance,
                                                                  const ParticleUnit &particle,
                                                                  const ParticleEffectState &state) const {

	const ParticleMotionParams &params = state.params;
	const ParticleEmitterSettings &emitter = instance.definition->emitter;
	const bool isRateMode = emitter.spawnMode == ParticleSpawnMode::Rate;

	// Rateの粒は、Stateの時間ではなく自分の年齢で動く。
	// Burstの粒は、staggerが指定されていると粒番号ぶんだけ動き出しが遅れる
	const float particleTime =
	    isRateMode ? particle.age
	               : std::max(instance.stateTime - params.stagger * static_cast<float>(particle.index), 0.0f);
	const float motionDuration = isRateMode ? emitter.lifetime : state.duration;
	const float durationT = state.loop && !isRateMode
	                            ? EvaluateLoopProgress(particleTime, motionDuration)
	                            : (motionDuration > 0.0f ? Clamp01(particleTime / motionDuration) : 1.0f);
	const float easedT = EvaluateEase(state.easeType, durationT);
	const DirectX::XMFLOAT3 basePosition = AddFloat3(instance.position, params.localPosition);
	const float angleTime = state.loop && !isRateMode ? instance.effectTime : particleTime;
	const float angle = angleTime * params.angularSpeed + particle.phase;

	// spreadは、全粒が同じ点へ集まらないように、粒ごとの向きへ散らす距離
	const DirectX::XMFLOAT3 scatterOffset = ScaleFloat3(particle.scatterDirection, params.spread);

	// Rateの粒は湧いた瞬間から自分の軌道上にいるため、開始位置からの補間は使わない（blendT = 1）。
	// Burstの粒は、State切り替え時の開始位置から目標位置へ補間する
	const float blendT =
	    isRateMode ? 1.0f : (state.duration > 0.0f ? easedT : Clamp01(particleTime / StateTransitionBlendSeconds));

	DirectX::XMFLOAT3 position;
	if (state.motionType == ParticleMotionType::Bezier) {

		const DirectX::XMFLOAT3 start = particle.stateStartPosition;
		const DirectX::XMFLOAT3 end = AddFloat3(basePosition, scatterOffset);
		const DirectX::XMFLOAT3 midpoint = ScaleFloat3(AddFloat3(start, end), 0.5f);
		const DirectX::XMFLOAT3 control = AddFloat3(midpoint, params.controlOffset);
		position = BezierFloat3(start, control, end, easedT);

	} else {

		DirectX::XMFLOAT3 targetPosition = basePosition;
		if (state.motionType == ParticleMotionType::Orbit) {

			const float radius = params.radius + (params.radiusTo - params.radius) * easedT;
			const float height = params.heightFrom + (params.heightTo - params.heightFrom) * easedT;
			const OrbitBasis basis = MakeOrbitBasis(params.direction);
			const DirectX::XMFLOAT3 radialOffset = AddFloat3(ScaleFloat3(basis.right, std::sin(angle) * radius),
			                                                 ScaleFloat3(basis.forward, std::cos(angle) * radius));
			const DirectX::XMFLOAT3 axisOffset = ScaleFloat3(basis.axis, height);
			targetPosition = AddFloat3(basePosition, AddFloat3(radialOffset, axisOffset));

		} else if (state.motionType == ParticleMotionType::Sphere) {

			targetPosition = AddFloat3(basePosition, {std::sin(angle) * params.radius,
			                                          std::sin(angle * SphereVerticalAngleScale + particle.phase) *
			                                              params.radius * SphereVerticalRadiusScale,
			                                          std::cos(angle) * params.radius});

		}

		targetPosition = AddFloat3(targetPosition, scatterOffset);
		position = LerpFloat3(particle.stateStartPosition, targetPosition, blendT);

	}

	// ノイズは前Stateの強さから現在Stateの強さへ補間し、State切り替えで揺らぎが急変しないようにする。
	// 揺らぎ自体はeffectTime基準なので、Stateをまたいでも波が途切れない
	const float noiseStrength =
	    instance.stateStartNoiseStrength + (params.noiseStrength - instance.stateStartNoiseStrength) * blendT;
	if (noiseStrength > 0.0f) {

		const DirectX::XMFLOAT3 noiseOffset =
		    EvaluateNoiseOffset(instance.effectTime * params.noiseSpeed, particle.phase);
		position = AddFloat3(position, ScaleFloat3(noiseOffset, noiseStrength));

	}

	// Instance位置を中心に広がりを拡大・縮小する。Trailは位置の履歴なので同じ倍率で広がる。
	if (instance.scale != 1.0f) {

		const DirectX::XMFLOAT3 offset = {position.x - instance.position.x, position.y - instance.position.y,
		                                  position.z - instance.position.z};
		position = AddFloat3(instance.position, ScaleFloat3(offset, instance.scale));

	}

	return position;

}

/// <summary>
/// 0〜1の正規化進行率へ指定Ease Curveを適用する。
/// </summary>
/// <param name="easeType">Particle補間に使用するEase種別</param>
/// <param name="t">0〜1の進み</param>
/// <returns>進みに曲線を掛けた0〜1の値</returns>
float ParticleEffectManager::EvaluateEase(ParticleEaseType easeType, float t) const {

	t = Clamp01(t);

	if (easeType == ParticleEaseType::EaseInOutSine) {

		return -(std::cos(DirectX::XM_PI * t) - 1.0f) * 0.5f;

	}

	if (easeType == ParticleEaseType::EaseOutCubic) {

		const float oneMinusT = 1.0f - t;
		return 1.0f - oneMinusT * oneMinusT * oneMinusT;

	}

	if (easeType == ParticleEaseType::EaseOutBack) {

		const float shiftedT = t - 1.0f;
		return 1.0f + (EaseOutBackOvershoot + 1.0f) * shiftedT * shiftedT * shiftedT +
		       EaseOutBackOvershoot * shiftedT * shiftedT;

	}

	if (easeType == ParticleEaseType::EaseOutExpo) {

		if (t >= 1.0f) {

			return 1.0f;

		}

		return 1.0f - std::pow(2.0f, -10.0f * t);

	}

	return t;

}
