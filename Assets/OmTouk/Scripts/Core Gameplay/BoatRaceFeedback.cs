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
        AudioSource _water;
        AudioSource _effects;
        float _nextImpact;
        float _nextPaddle;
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

            var sources = new GameObject("Boat Audio");
            sources.transform.SetParent(transform, false);
            _water = CreateSource(sources);
            _water.clip = feedback.BoatWaterLoop;
            _water.loop = true;
            _water.volume = 0f;
            _effects = CreateSource(sources);
            _effects.volume = 0.8f;
            if (_opponent == null) _boat.OnPaddleEvaluated += PlayerPaddle;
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
        }

        internal void StopSound()
        {
            if (_water != null)
            {
                _water.Stop();
                _water.volume = 0f;
            }
            if (_effects != null) _effects.Stop();
            _nextImpact = _nextPaddle = 0f;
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

            if (_opponent != null && speed > 8f && Time.time >= _nextPaddle)
            {
                Paddle(0.33f);
                _nextPaddle = Time.time + 0.78f + _racerId * 0.09f;
            }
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
            Paddle(grade == PaddleGrade.Perfect ? 0.78f : grade == PaddleGrade.Good ? 0.62f : 0.43f);
        }

        void Paddle(float volume)
        {
            _paddleSide = -_paddleSide;
            Vector3 side = transform.right * _paddleSide;
            if (_feedback.PaddleSplash != null)
                _effects.PlayOneShot(_feedback.PaddleSplash, volume);
            _feedback.EmitSplash(transform.position + side * 1.18f, side * 1.55f + Vector3.up * 1.45f, 5);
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
            _feedback.EmitSplash(contact.point, contact.normal + Vector3.up * 1.6f, strength > 0.5f ? 9 : 4);
        }
    }
}
