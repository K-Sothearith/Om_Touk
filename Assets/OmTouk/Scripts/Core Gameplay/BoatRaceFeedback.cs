using UnityEngine;

namespace OmTouk.Gameplay
{
    [DisallowMultipleComponent]
    public sealed class BoatRaceFeedback : MonoBehaviour
    {
        const float CollisionCooldown = 0.32f;
        const float NearbyDistance = 50f;

        RaceFeedback _feedback;
        Player_controller _boat;
        AiBoatController _opponent;
        OmToukBoatCrewRig _crewRig;
        AudioSource _water;
        AudioSource _effects;
        float _nextImpact;
        float _nextPaddle;
        float _wakeTimer;
        int _paddleSide = 1;
        int _racerId;

        bool CanPlay => isActiveAndEnabled && _feedback != null && _feedback.IsRacing &&
            (_opponent == null ? _boat.ControlEnabled : !_opponent.HasFinished && _opponent.isActiveAndEnabled);

        internal void Initialize(RaceFeedback feedback, Player_controller boat, AiBoatController opponent, int racerId)
        {
            _feedback = feedback;
            _boat = boat;
            _opponent = opponent;
            _racerId = racerId;
            _crewRig = boat != null ? boat.GetComponent<OmToukBoatCrewRig>() : null;

            var sources = new GameObject("Boat Audio");
            sources.transform.SetParent(transform, false);
            _water = CreateSource(sources);
            _water.clip = feedback.BoatWaterLoop;
            _water.loop = true;
            _water.volume = 0f;
            _effects = CreateSource(sources);
            _effects.volume = 0.8f;
            if (_opponent == null) _boat.OnPaddleEvaluated += PlayerPaddle;
            if (_crewRig != null && _opponent != null)
                _crewRig.OnSynchronizedStrokeDip += AiStrokeDip;
        }

        AudioSource CreateSource(GameObject sourceObject)
        {
            var source = sourceObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = _opponent == null ? 0f : 1f;
            source.rolloffMode = AudioRolloffMode.Linear;
            source.minDistance = 6f;
            source.maxDistance = NearbyDistance;
            source.dopplerLevel = 0f;
            source.priority = _opponent == null ? 80 : 150;
            return source;
        }

        void OnDisable() => StopSound();

        void OnDestroy()
        {
            if (_boat != null) _boat.OnPaddleEvaluated -= PlayerPaddle;
            if (_crewRig != null) _crewRig.OnSynchronizedStrokeDip -= AiStrokeDip;
        }

        internal void StopSound()
        {
            if (_water != null)
            {
                _water.Stop();
                _water.volume = 0f;
            }
            if (_effects != null) _effects.Stop();
            _nextImpact = _nextPaddle = _wakeTimer = 0f;
        }

        void LateUpdate()
        {
            if (_water == null) return;
            if (!CanPlay || !ListenerIsNear())
            {
                if (_water.isPlaying || _effects.isPlaying || _water.volume > 0f) StopSound();
                return;
            }

            float speed = Mathf.Max(0f, _boat.ForwardSpeed);
            float movement = Mathf.InverseLerp(1.5f, 55f, speed);
            float volume = (_opponent == null ? 0.20f : 0.15f) * movement;
            _water.volume = Mathf.MoveTowards(_water.volume, volume, Time.deltaTime * 0.85f);
            _water.pitch = Mathf.Lerp(0.82f, 1.12f, movement);
            if (_water.clip != null && _water.volume > 0.005f && !_water.isPlaying) _water.Play();
            if (_water.volume <= 0.005f && _water.isPlaying) _water.Stop();

            if (_opponent != null && _crewRig == null && speed > 8f && Time.time >= _nextPaddle)
            {
                Paddle(0.33f, 0.6f);
                _nextPaddle = Time.time + 0.78f + _racerId * 0.09f;
            }

            if (speed > 4f)
            {
                _wakeTimer -= Time.deltaTime;
                if (_wakeTimer <= 0f)
                {
                    _wakeTimer = Mathf.Lerp(0.14f, 0.045f, movement);
                    EmitHullWake(movement);
                }
            }
        }

        void EmitHullWake(float movement)
        {
            Vector3 back = -transform.forward;
            Vector3 right = transform.right;
            int bowCount = movement > 0.45f ? 2 : 1;

            if (_crewRig != null)
            {
                _feedback.EmitSplash(_crewRig.GetBowSprayWorldPosition(-1), (-right * 1.4f + back * 1.8f + Vector3.up * 0.75f) * (0.6f + movement * 0.8f), bowCount);
                _feedback.EmitSplash(_crewRig.GetBowSprayWorldPosition(+1), (right * 1.4f + back * 1.8f + Vector3.up * 0.75f) * (0.6f + movement * 0.8f), bowCount);
                _feedback.EmitSplash(_crewRig.GetSternWakeWorldPosition(), (back * 2.2f + Vector3.up * 0.45f) * (0.5f + movement * 0.8f), movement > 0.55f ? 2 : 1);
            }
            else
            {
                _feedback.EmitSplash(transform.position + transform.forward * 2.6f - right * 0.8f, (-right + back + Vector3.up * 0.6f) * (0.6f + movement * 0.7f), 1);
                _feedback.EmitSplash(transform.position + transform.forward * 2.6f + right * 0.8f, (right + back + Vector3.up * 0.6f) * (0.6f + movement * 0.7f), 1);
            }
        }

        void AiStrokeDip(float strength, int seatIndex)
        {
            if (!CanPlay || !ListenerIsNear()) return;
            Paddle(Mathf.Lerp(0.22f, 0.40f, strength), strength);
        }

        bool ListenerIsNear()
        {
            Transform listener = _feedback.Listener;
            return _opponent == null || (listener != null &&
                (listener.position - transform.position).sqrMagnitude < NearbyDistance * NearbyDistance);
        }

        void PlayerPaddle(PaddleGrade grade, int combo)
        {
            if (!CanPlay) return;
            float strength = grade == PaddleGrade.Perfect ? 1.0f : grade == PaddleGrade.Good ? 0.75f : 0.40f;
            float volume = grade == PaddleGrade.Perfect ? 0.78f : grade == PaddleGrade.Good ? 0.62f : 0.43f;
            Paddle(volume, strength);
        }

        void Paddle(float volume, float strength)
        {
            _paddleSide = -_paddleSide;
            if (_feedback.PaddleSplash != null)
                _effects.PlayOneShot(_feedback.PaddleSplash, volume);

            if (_crewRig != null)
            {
                int perBlade = strength >= 0.9f ? 4 : strength >= 0.65f ? 3 : 2;
                for (int i = 0; i < 3; i++)
                {
                    float sideSign = (i % 2 == 0) ? 1f : -1f;
                    Vector3 bladePos = _crewRig.GetBladeWorldPosition(i);
                    Vector3 sprayVel = transform.right * (sideSign * (1.2f + strength * 0.8f))
                        - transform.forward * (0.9f + strength * 0.6f)
                        + Vector3.up * (1.1f + strength * 0.7f);
                    _feedback.EmitSplash(bladePos, sprayVel, perBlade);
                }
            }
            else
            {
                Vector3 side = transform.right * _paddleSide;
                _feedback.EmitSplash(transform.position + side * 1.18f, side * 1.55f + Vector3.up * 1.45f, 5);
            }
        }

        void OnCollisionEnter(Collision collision)
        {
            if (!CanPlay || !ListenerIsNear() || Time.time < _nextImpact || collision.contactCount == 0) return;

            float impulsePerMass = collision.impulse.magnitude / Mathf.Max(1f, _boat.Body.mass);
            if (impulsePerMass < 1.2f) return;
            _nextImpact = Time.time + CollisionCooldown;

            bool stone = false;
            for (Transform hit = collision.collider.transform; hit != null; hit = hit.parent)
            {
                if (hit.name.StartsWith("River Rock", System.StringComparison.OrdinalIgnoreCase))
                {
                    stone = true;
                    break;
                }
            }

            float strength = Mathf.InverseLerp(1.2f, 22f, impulsePerMass);
            AudioClip clip = stone ? _feedback.StoneImpact : _feedback.WoodAndBankImpact;
            if (clip != null)
                _effects.PlayOneShot(clip, Mathf.Lerp(0.1f, _opponent == null ? 0.66f : 0.49f, strength));
            ContactPoint contact = collision.GetContact(0);
            int burstCount = Mathf.RoundToInt(Mathf.Lerp(6f, stone ? 18f : 14f, strength));
            Vector3 upSpray = contact.normal * (1.2f + strength * 2.2f) + Vector3.up * (1.5f + strength * 2.0f);
            _feedback.EmitSplash(contact.point, upSpray, burstCount);
            if (strength > 0.35f)
            {
                _feedback.EmitSplash(contact.point + transform.right * 0.45f, upSpray * 0.7f + transform.right * 1.2f, burstCount / 2);
                _feedback.EmitSplash(contact.point - transform.right * 0.45f, upSpray * 0.7f - transform.right * 1.2f, burstCount / 2);
            }
            if (_crewRig != null)
                _crewRig.TriggerImpactJolt(contact.normal, strength);
        }
    }
}
