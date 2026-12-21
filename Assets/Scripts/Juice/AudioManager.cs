using System.Collections.Generic;
using UnityEngine;
using NightCast.Core.Events;

namespace NightCast.Juice
{
    /// <summary>
    /// Sistema de audio integral de Night Cast (Fase 2):
    /// - Carraca de freno procedural thread-safe (OnAudioFilterRead con campos volatile + activacion bajo demanda)
    /// - Pool de 4 canales SFX independientes (evita pitch bleed entre truenos/fanfarrias/clicks)
    /// - Musica Lofi Nocturna + transicion dinamica a musica de Jefe
    /// - Ambiente maritimo + ducking automatico durante voces
    /// - Descarga automatica de clips de voz largos tras finalizar reproduccion
    /// - Suscripcion limpia a EventBus en OnEnable/OnDisable/OnDestroy
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public class AudioManager : MonoBehaviour
    {
        private const int SfxPoolSize = 4;

        private float _sampleRate = 48000f;
        private float _phase = 0f;
        private double _dspTime = 0.0;

        // Campos sincronizados de forma atomica entre hilo principal y hilo de audio DSP
        private volatile int _tensionMilli;
        private volatile int _sfxVolMilli = 10000;
        private volatile bool _isFishRunning;
        private volatile bool _isMuted;

        private float _musicVolumeScale = 1.0f;
        private float _sfxVolumeScale = 1.0f;

        public float TargetTension
        {
            get => _tensionMilli * 0.0001f;
            set
            {
                float clamped = value < 0f ? 0f : (value > 1f ? 1f : value);
                _tensionMilli = Mathf.RoundToInt(clamped * 10000f);
                UpdateProceduralSourcePlayback();
            }
        }

        public bool IsFishRunning
        {
            get => _isFishRunning;
            set
            {
                _isFishRunning = value;
                UpdateProceduralSourcePlayback();
            }
        }

        public bool IsMuted => _isMuted;

        private AudioSource _reelProceduralSource;
        private AudioClip _reelDummyClip;
        private AudioSource _musicSourceA;
        private AudioSource _musicSourceB;
        private int _activeMusicIndex;
        private float _musicCrossfade = 1.0f;
        private const float MusicCrossfadeDuration = 0.65f;
        private AudioSource _ambienceSource;
        private AudioSource[] _sfxPool;
        private int _sfxPoolCursor;
        private AudioSource _voiceSource;
        private AudioClip _activeVoiceClip;

        // Solo cachea clips reutilizados (musica, ambiente, SFX); las voces largas se liberan al terminar
        private readonly Dictionary<string, AudioClip> _clipCache = new Dictionary<string, AudioClip>();
        private string _currentMusicKey = "";
        private string _currentAmbienceKey = "";
        private float _musicBaseVolume = 0.28f;
        private float _prevMusicBaseVolume = 0.28f;
        private float _ambBaseVolume = 0.24f;

        // EventBus bindings
        private EventBinding<PlaySfxEvent> _sfxBinding;
        private EventBinding<PlayMusicEvent> _musicBinding;
        private EventBinding<PlayAmbienceEvent> _ambienceBinding;
        private EventBinding<PlayVoiceEvent> _voiceBinding;
        private EventBinding<StopVoiceEvent> _stopVoiceBinding;
        private EventBinding<AudioMuteChangedEvent> _muteBinding;
        private EventBinding<AudioVolumeChangedEvent> _volumeBinding;
        private EventBinding<TensionAudioEvent> _tensionBinding;
        private bool _eventsRegistered;

        private void Awake()
        {
            int sr = AudioSettings.outputSampleRate;
            if (sr > 0) _sampleRate = sr;
            int dummyRate = sr > 0 ? sr : 48000;

            // Canal 0: Carraca procedural en este mismo GameObject (solo se reproduce cuando el pez tira)
            _reelProceduralSource = GetComponent<AudioSource>();
            _reelProceduralSource.spatialBlend = 0f;
            _reelProceduralSource.loop = true;
            _reelProceduralSource.playOnAwake = false;
            _reelDummyClip = AudioClip.Create("ReelDummy", dummyRate, 1, dummyRate, false);
            _reelProceduralSource.clip = _reelDummyClip;

            _musicSourceA = CreateChannel("MusicChannelA", true, _musicBaseVolume);
            _musicSourceB = CreateChannel("MusicChannelB", true, 0f);
            _activeMusicIndex = 0;
            _musicCrossfade = 1.0f;
            _ambienceSource = CreateChannel("AmbienceChannel", true, _ambBaseVolume);
            _voiceSource = CreateChannel("VoiceChannel", false, 1.0f);

            _sfxPool = new AudioSource[SfxPoolSize];
            for (int i = 0; i < SfxPoolSize; i++)
            {
                _sfxPool[i] = CreateChannel("SfxChannel_" + i, false, 0.72f);
            }

            _sfxBinding = new EventBinding<PlaySfxEvent>(e => PlaySfx(e.ClipName, e.VolumeScale, e.Pitch));
            _musicBinding = new EventBinding<PlayMusicEvent>(e => PlayMusic(e.ClipName, e.Volume));
            _ambienceBinding = new EventBinding<PlayAmbienceEvent>(e => PlayAmbience(e.ClipName, e.Volume));
            _voiceBinding = new EventBinding<PlayVoiceEvent>(e => PlayVoice(e.ClipName));
            _stopVoiceBinding = new EventBinding<StopVoiceEvent>(StopVoice);
            _muteBinding = new EventBinding<AudioMuteChangedEvent>(e => SetMuted(e.IsMuted));
            _volumeBinding = new EventBinding<AudioVolumeChangedEvent>(e => SetVolumes(e.MusicVolume, e.SfxVolume));
            _tensionBinding = new EventBinding<TensionAudioEvent>(e =>
            {
                TargetTension = e.NormalizedTension;
                IsFishRunning = e.IsFishRunning;
            });
        }

        private void OnEnable()
        {
            RegisterEvents();
        }

        private void OnDisable()
        {
            UnregisterEvents();
        }

        private void OnDestroy()
        {
            UnregisterEvents();
            ReleaseVoiceClip();
            if (_reelDummyClip != null)
            {
                Destroy(_reelDummyClip);
                _reelDummyClip = null;
            }
            _clipCache.Clear();
        }

        private void RegisterEvents()
        {
            if (_eventsRegistered || _sfxBinding == null) return;
            EventBus<PlaySfxEvent>.Register(_sfxBinding);
            EventBus<PlayMusicEvent>.Register(_musicBinding);
            EventBus<PlayAmbienceEvent>.Register(_ambienceBinding);
            EventBus<PlayVoiceEvent>.Register(_voiceBinding);
            EventBus<StopVoiceEvent>.Register(_stopVoiceBinding);
            EventBus<AudioMuteChangedEvent>.Register(_muteBinding);
            EventBus<AudioVolumeChangedEvent>.Register(_volumeBinding);
            EventBus<TensionAudioEvent>.Register(_tensionBinding);
            _eventsRegistered = true;
        }

        private void UnregisterEvents()
        {
            if (!_eventsRegistered) return;
            EventBus<PlaySfxEvent>.Deregister(_sfxBinding);
            EventBus<PlayMusicEvent>.Deregister(_musicBinding);
            EventBus<PlayAmbienceEvent>.Deregister(_ambienceBinding);
            EventBus<PlayVoiceEvent>.Deregister(_voiceBinding);
            EventBus<StopVoiceEvent>.Deregister(_stopVoiceBinding);
            EventBus<AudioMuteChangedEvent>.Deregister(_muteBinding);
            EventBus<AudioVolumeChangedEvent>.Deregister(_volumeBinding);
            EventBus<TensionAudioEvent>.Deregister(_tensionBinding);
            _eventsRegistered = false;
        }

        private AudioSource CreateChannel(string childName, bool loop, float vol)
        {
            var go = new GameObject(childName);
            go.transform.SetParent(transform, false);
            var src = go.AddComponent<AudioSource>();
            src.spatialBlend = 0f;
            src.loop = loop;
            src.playOnAwake = false;
            src.volume = vol;
            return src;
        }

        private AudioClip LoadCachedClip(string clipName)
        {
            if (string.IsNullOrEmpty(clipName)) return null;
            if (_clipCache.TryGetValue(clipName, out AudioClip cached) && cached != null)
            {
                return cached;
            }
            AudioClip clip = Resources.Load<AudioClip>("Audio/" + clipName);
            if (clip != null)
            {
                _clipCache[clipName] = clip;
            }
            return clip;
        }

        private void UpdateProceduralSourcePlayback()
        {
            if (_reelProceduralSource == null) return;
            bool shouldPlay = _isFishRunning && !_isMuted && _tensionMilli > 10;
            if (shouldPlay && !_reelProceduralSource.isPlaying)
            {
                _reelProceduralSource.Play();
            }
            else if (!shouldPlay && _reelProceduralSource.isPlaying)
            {
                _reelProceduralSource.Stop();
            }
        }

        public void SetMuted(bool muted)
        {
            _isMuted = muted;
            AudioListener.volume = muted ? 0f : 1f;
            UpdateProceduralSourcePlayback();
        }

        public void SetVolumes(float musicVolume, float sfxVolume)
        {
            _musicVolumeScale = Mathf.Clamp01(musicVolume);
            _sfxVolumeScale = Mathf.Clamp01(sfxVolume);
            _sfxVolMilli = Mathf.RoundToInt(_sfxVolumeScale * 10000f);
            if (_voiceSource != null) _voiceSource.volume = 1.0f * _sfxVolumeScale;
            UpdateProceduralSourcePlayback();
        }

        private AudioSource ActiveMusicSource => _activeMusicIndex == 0 ? _musicSourceA : _musicSourceB;
        private AudioSource InactiveMusicSource => _activeMusicIndex == 0 ? _musicSourceB : _musicSourceA;

        public void PlayMusic(string clipName, float volume = 0.28f)
        {
            if (_musicSourceA == null || _musicSourceB == null) return;
            if (_currentMusicKey == clipName && ActiveMusicSource.isPlaying)
            {
                _musicBaseVolume = volume;
                return;
            }

            _currentMusicKey = clipName;
            AudioClip clip = LoadCachedClip(clipName);
            if (clip == null)
            {
                StopMusic();
                return;
            }

            AudioSource prev = ActiveMusicSource;
            bool hadPrevPlaying = prev.isPlaying;
            _prevMusicBaseVolume = _musicBaseVolume;
            _musicBaseVolume = volume;

            if (hadPrevPlaying)
            {
                _activeMusicIndex = 1 - _activeMusicIndex;
                AudioSource next = ActiveMusicSource;
                next.clip = clip;
                next.volume = 0f;
                next.Play();
                _musicCrossfade = 0f;
            }
            else
            {
                prev.clip = clip;
                prev.volume = volume * _musicVolumeScale;
                prev.Play();
                _musicCrossfade = 1f;
            }
        }

        public void StopMusic()
        {
            _currentMusicKey = "";
            _musicCrossfade = 1f;
            if (_musicSourceA != null) _musicSourceA.Stop();
            if (_musicSourceB != null) _musicSourceB.Stop();
        }

        public void PlayAmbience(string clipName, float volume = 0.24f)
        {
            _ambBaseVolume = volume;
            if (_ambienceSource == null) return;
            if (_currentAmbienceKey == clipName && _ambienceSource.isPlaying) return;
            _currentAmbienceKey = clipName;

            AudioClip clip = LoadCachedClip(clipName);
            if (clip == null)
            {
                _ambienceSource.Stop();
                return;
            }
            _ambienceSource.clip = clip;
            _ambienceSource.volume = volume * _musicVolumeScale;
            _ambienceSource.Play();
        }

        public void StopAmbience()
        {
            _currentAmbienceKey = "";
            if (_ambienceSource != null) _ambienceSource.Stop();
        }

        public void PlaySfx(string clipName, float volumeScale = 1.0f, float pitch = 1.0f)
        {
            if (_sfxPool == null || _sfxPool.Length == 0 || _isMuted) return;
            AudioClip clip = LoadCachedClip(clipName);
            if (clip == null) return;

            AudioSource src = SelectAvailableSfxChannel();
            src.pitch = Mathf.Clamp(pitch, 0.7f, 1.4f);
            src.volume = 0.72f * Mathf.Clamp01(volumeScale) * _sfxVolumeScale;
            src.clip = clip;
            src.Play();
        }

        private AudioSource SelectAvailableSfxChannel()
        {
            for (int i = 0; i < _sfxPool.Length; i++)
            {
                int idx = (_sfxPoolCursor + i) % _sfxPool.Length;
                if (!_sfxPool[idx].isPlaying)
                {
                    _sfxPoolCursor = (idx + 1) % _sfxPool.Length;
                    return _sfxPool[idx];
                }
            }
            AudioSource fallback = _sfxPool[_sfxPoolCursor];
            _sfxPoolCursor = (_sfxPoolCursor + 1) % _sfxPool.Length;
            return fallback;
        }

        public void PlayVoice(string clipName)
        {
            if (_voiceSource == null) return;
            StopVoice();
            if (_isMuted || string.IsNullOrEmpty(clipName)) return;

            AudioClip clip = Resources.Load<AudioClip>("Audio/" + clipName);
            if (clip == null) return;

            _activeVoiceClip = clip;
            _voiceSource.clip = clip;
            _voiceSource.volume = 1.0f * _sfxVolumeScale;
            _voiceSource.Play();
        }

        public void StopVoice()
        {
            if (_voiceSource != null)
            {
                if (_voiceSource.isPlaying) _voiceSource.Stop();
                _voiceSource.clip = null;
            }
            ReleaseVoiceClip();
        }

        private void ReleaseVoiceClip()
        {
            if (_activeVoiceClip != null)
            {
                Resources.UnloadAsset(_activeVoiceClip);
                _activeVoiceClip = null;
            }
        }

        private void Update()
        {
            // Liberar clip de voz largo en cuanto finaliza su reproduccion
            bool voiceSpeaking = _voiceSource != null && _voiceSource.isPlaying;
            if (!voiceSpeaking && _activeVoiceClip != null)
            {
                _voiceSource.clip = null;
                ReleaseVoiceClip();
            }

            // Ducking suave de musica y ambiente + crossfade fluido entre Lofi y Jefe
            float duckMult = voiceSpeaking ? 0.28f : 1.0f;
            float dt = Mathf.Min(Time.deltaTime, 0.05f);

            if (_musicCrossfade < 1.0f)
            {
                _musicCrossfade = Mathf.MoveTowards(_musicCrossfade, 1.0f, dt / MusicCrossfadeDuration);
            }

            AudioSource activeMusic = ActiveMusicSource;
            AudioSource fadingMusic = InactiveMusicSource;

            if (activeMusic != null && activeMusic.isPlaying)
            {
                float targetActive = _musicBaseVolume * _musicVolumeScale * duckMult * _musicCrossfade;
                activeMusic.volume = Mathf.MoveTowards(activeMusic.volume, targetActive, dt * 1.6f);
            }
            if (fadingMusic != null && fadingMusic.isPlaying)
            {
                float targetFade = _prevMusicBaseVolume * _musicVolumeScale * duckMult * (1.0f - _musicCrossfade);
                fadingMusic.volume = targetFade;
                if (_musicCrossfade >= 0.999f)
                {
                    fadingMusic.Stop();
                    fadingMusic.volume = 0f;
                }
            }

            float targetAmb = (voiceSpeaking ? _ambBaseVolume * 0.36f : _ambBaseVolume) * _musicVolumeScale;
            if (_ambienceSource != null)
            {
                _ambienceSource.volume = Mathf.MoveTowards(_ambienceSource.volume, targetAmb, dt * 1.2f);
            }
        }

        private void OnAudioFilterRead(float[] data, int channels)
        {
            if (_sampleRate <= 0f || _isMuted || !_isFishRunning) return;

            float clampedTension = _tensionMilli * 0.0001f;
            if (clampedTension < 0f) clampedTension = 0f;
            else if (clampedTension > 1f) clampedTension = 1f;

            float sfxScale = _sfxVolMilli * 0.0001f;
            float volume = (0.04f + clampedTension * 0.16f) * sfxScale;
            if (volume <= 0.0001f) return;

            float frequency = 420f + (clampedTension * 1080f);
            float lfoRate = 32.0f + (clampedTension * 38.0f);
            float phaseIncrement = frequency / _sampleRate;
            double timeIncrement = 1.0 / _sampleRate;

            for (int i = 0; i < data.Length; i += channels)
            {
                _phase += phaseIncrement;
                if (_phase > 1f) _phase -= 1f;

                _dspTime += timeIncrement;

                float lfo = System.Math.Sin(_dspTime * lfoRate) > 0.0 ? 1f : 0f;
                float val = (_phase * 2f - 1f) * volume * lfo;

                for (int c = 0; c < channels; c++)
                {
                    data[i + c] += val;
                }
            }
        }
    }
}
