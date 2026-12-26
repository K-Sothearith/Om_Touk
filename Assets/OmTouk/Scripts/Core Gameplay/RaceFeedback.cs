using System.Collections.Generic;
using UnityEngine;

namespace OmTouk.Gameplay
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(RaceManager))]
    public sealed class RaceFeedback : MonoBehaviour
    {
        [Header("Boat Sounds")]
        [SerializeField] AudioClip paddleSplash;
        [SerializeField] AudioClip boatWaterLoop;
        [SerializeField] AudioClip stoneImpact;
        [SerializeField] AudioClip woodAndBankImpact;

        [Header("Race Cues")]
        [SerializeField] AudioClip countdownTap;
        [SerializeField] AudioClip raceGo;
        [SerializeField] AudioClip raceFinish;
        [SerializeField] AudioClip recoveryCue;

        [Header("Shared Splash")]
        [SerializeField] Material splashMaterial;

        readonly List<BoatRaceFeedback> _boats = new List<BoatRaceFeedback>(4);
        RaceManager _race;
        AudioSource _cueSource;
        ParticleSystem _splash;
        GUIStyle _recoveryStyle;
        float _recoveryBannerUntil;

        internal AudioClip PaddleSplash => paddleSplash;
        internal AudioClip BoatWaterLoop => boatWaterLoop;
        internal AudioClip StoneImpact => stoneImpact;
        internal AudioClip WoodAndBankImpact => woodAndBankImpact;
        internal bool IsRacing => isActiveAndEnabled && _race.CurrentState == RaceState.Racing;
        internal Transform Listener => _race.followCamera != null ? _race.followCamera.transform : null;

        void Awake()
        {
            _race = GetComponent<RaceManager>();
            GameObject cues = new GameObject("Race Cues");
            cues.transform.SetParent(transform, false);
            _cueSource = cues.AddComponent<AudioSource>();
            _cueSource.playOnAwake = false;
            _cueSource.spatialBlend = 0f;
            CreateSplash();
        }

        void OnEnable()
        {
            _race.OnStateChanged += HandleState;
            _race.OnCountdownChanged += PlayCountdown;
            _race.OnRaceFinished += PlayFinish;
            _race.OnRacerRecovered += HandleRecovery;
            AttachBoats();
        }

        void OnDisable()
        {
            _race.OnStateChanged -= HandleState;
            _race.OnCountdownChanged -= PlayCountdown;
            _race.OnRaceFinished -= PlayFinish;
            _race.OnRacerRecovered -= HandleRecovery;
            HandleState(RaceState.PreRace);
        }

        void AttachBoats()
        {
            _boats.RemoveAll(boat => boat == null);
            foreach (RacerProgress racer in _race.Racers)
            {
                if (!racer.Boat.TryGetComponent(out BoatRaceFeedback feedback))
                    feedback = racer.Boat.gameObject.AddComponent<BoatRaceFeedback>();
                if (_boats.Contains(feedback)) continue;

                feedback.Initialize(this, racer.Boat, racer.Opponent, racer.RacerId);
                _boats.Add(feedback);
            }
        }

        void HandleState(RaceState state)
        {
            if (_cueSource != null) _cueSource.Stop();
            if (state == RaceState.Racing)
            {
                AttachBoats();
                return;
            }

            foreach (BoatRaceFeedback feedback in _boats)
                if (feedback != null) feedback.StopSound();
            if (_splash != null)
                _splash.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            _recoveryBannerUntil = 0f;
            _race.raceUi?.HideRecoveryNotification();
        }

        void PlayCountdown(int step, bool go)
        {
            if (go)
            {
                PlayCue(raceGo, 0.35f, 1f);
            }
            else if (step > 0)
            {
                AttachBoats();
                PlayCue(countdownTap, 0.28f, step == 1 ? 1.14f : 1f);
            }
        }

        void PlayFinish(float time, float bestTime, bool newBest) => PlayCue(raceFinish, 0.36f, 1f);

        void HandleRecovery(RacerProgress racer)
        {
            if (racer.Boat.TryGetComponent(out BoatRaceFeedback feedback))
                feedback.StopSound();
            if (racer.Boat != _race.playerBoat) return;

            PlayCue(recoveryCue, 0.26f, 1f);
            EmitSplash(racer.Boat.Body.position, Vector3.up * 1.7f, 9);
            _recoveryBannerUntil = Time.unscaledTime + 1.8f;
            _race.raceUi?.ShowRecoveryNotification(_recoveryBannerUntil);
        }

        void PlayCue(AudioClip clip, float volume, float pitch)
        {
            if (clip == null) return;
            _cueSource.Stop();
            _cueSource.clip = clip;
            _cueSource.volume = volume;
            _cueSource.pitch = pitch;
            _cueSource.Play();
        }

        internal void EmitSplash(Vector3 position, Vector3 velocity, int count)
        {
            if (_splash == null || !IsRacing) return;
            if (!_splash.isPlaying) _splash.Play();

            _splash.transform.position = position + Vector3.up * 0.08f;
            _splash.Emit(new ParticleSystem.EmitParams
            {
                position = _splash.transform.position,
                velocity = velocity,
                applyShapeToPosition = true
            }, count);
        }

        void CreateSplash()
        {
            if (splashMaterial == null) return;

            GameObject spray = new GameObject("Shared Boat Splash");
            spray.SetActive(false);
            spray.transform.SetParent(transform, false);
            _splash = spray.AddComponent<ParticleSystem>();
            var main = _splash.main;
            main.playOnAwake = false;
            main.loop = true;
            main.maxParticles = 384;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.2f, 0.48f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.11f, 0.32f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.6f, 1.4f);
            main.startColor = new Color(0.79f, 0.94f, 1f, 0.72f);
            main.gravityModifier = 0.9f;
            var emission = _splash.emission;
            emission.enabled = false;
            var shape = _splash.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.32f;
            var fade = _splash.colorOverLifetime;
            fade.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
            fade.color = gradient;
            _splash.GetComponent<ParticleSystemRenderer>().sharedMaterial = splashMaterial;
            spray.SetActive(true);
        }

        void OnGUI()
        {
            if (_race.raceUi != null && _race.raceUi.HasGameplayHud) return;
            if (!IsRacing || Time.unscaledTime >= _recoveryBannerUntil) return;
            if (_recoveryStyle == null)
                _recoveryStyle = new GUIStyle(GUI.skin.box)
                {
                    alignment = TextAnchor.MiddleCenter,
                    fontSize = 17,
                    fontStyle = FontStyle.Bold
                };
            GUI.Box(new Rect((Screen.width - 190f) * 0.5f, Screen.height * 0.21f, 190f, 32f),
                "Boat recovered", _recoveryStyle);
        }
    }
}
