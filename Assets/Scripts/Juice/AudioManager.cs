using System.Collections.Generic;
using UnityEngine;

namespace NightCast.Juice
{
    /// <summary>
    /// Sistema de audio integral de Night Cast:
    /// - Carraca de freno procedural en tiempo real (OnAudioFilterRead)
    /// - Musica Lofi Nocturna + transicion dinamica a musica de Jefe
    /// - Ambiente maritimo (oleaje tranquilo / tormenta)
    /// - SFX de pesca y lonja
    /// - Doblaje de voz en espanol para Mateo y el Prologo (con ducking automatico de musica)
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public class AudioManager : MonoBehaviour
    {
        private float _sampleRate = 48000f;
        private float _phase = 0f;
        private double _dspTime = 0.0;

        public float TargetTension { get; set; }
        public bool IsFishRunning { get; set; }
        public bool IsMuted { get; private set; }

        private AudioSource _reelProceduralSource;
        private AudioSource _musicSource;
        private AudioSource _ambienceSource;
        private AudioSource _sfxSource;
        private AudioSource _voiceSource;

        private readonly Dictionary<string, AudioClip> _clipCache = new Dictionary<string, AudioClip>();
        private string _currentMusicKey = "";
        private string _currentAmbienceKey = "";
        private float _musicBaseVolume = 0.28f;
        private float _ambBaseVolume = 0.24f;

        private void Awake()
        {
            int sr = AudioSettings.outputSampleRate;
            if (sr > 0) _sampleRate = sr;

            // Canal 0: Carraca procedural en este mismo GameObject (recibe OnAudioFilterRead)
            _reelProceduralSource = GetComponent<AudioSource>();
            _reelProceduralSource.spatialBlend = 0f;
            _reelProceduralSource.loop = true;
            _reelProceduralSource.playOnAwake = false;
            _reelProceduralSource.clip = AudioClip.Create("ReelDummy", 44100, 1, 44100, false);
            _reelProceduralSource.Play();

            // Canales dedicados en hijos para no interferir con OnAudioFilterRead
            _musicSource = CreateChannel("MusicChannel", true, _musicBaseVolume);
            _ambienceSource = CreateChannel("AmbienceChannel", true, _ambBaseVolume);
            _sfxSource = CreateChannel("SfxChannel", false, 0.72f);
            _voiceSource = CreateChannel("VoiceChannel", false, 0.95f);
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

        private AudioClip LoadClip(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            if (_clipCache.TryGetValue(name, out AudioClip cached)) return cached;
            AudioClip clip = Resources.Load<AudioClip>("Audio/" + name);
            _clipCache[name] = clip;
            return clip;
        }

        public void SetMuted(bool muted)
        {
            IsMuted = muted;
            AudioListener.volume = muted ? 0f : 1f;
        }

        public void PlayMusic(string clipName, float volume = 0.28f)
        {
            _musicBaseVolume = volume;
            if (_currentMusicKey == clipName && _musicSource.isPlaying) return;
            _currentMusicKey = clipName;

            AudioClip clip = LoadClip(clipName);
            if (clip == null)
            {
                _musicSource.Stop();
                return;
            }
            _musicSource.clip = clip;
            _musicSource.volume = volume;
            _musicSource.Play();
        }

        public void StopMusic()
        {
            _currentMusicKey = "";
            if (_musicSource != null) _musicSource.Stop();
        }

        public void PlayAmbience(string clipName, float volume = 0.24f)
        {
            _ambBaseVolume = volume;
            if (_currentAmbienceKey == clipName && _ambienceSource.isPlaying) return;
            _currentAmbienceKey = clipName;

            AudioClip clip = LoadClip(clipName);
            if (clip == null)
            {
                _ambienceSource.Stop();
                return;
            }
            _ambienceSource.clip = clip;
            _ambienceSource.volume = volume;
            _ambienceSource.Play();
        }

        public void StopAmbience()
        {
            _currentAmbienceKey = "";
            if (_ambienceSource != null) _ambienceSource.Stop();
        }

        public void PlaySfx(string clipName, float volumeScale = 1.0f, float pitch = 1.0f)
        {
            if (_sfxSource == null || IsMuted) return;
            AudioClip clip = LoadClip(clipName);
            if (clip == null) return;
            _sfxSource.pitch = Mathf.Clamp(pitch, 0.7f, 1.4f);
            _sfxSource.PlayOneShot(clip, Mathf.Clamp01(volumeScale));
        }

        public void PlayVoice(string clipName)
        {
            if (_voiceSource == null) return;
            _voiceSource.Stop();
            if (IsMuted) return;

            AudioClip clip = LoadClip(clipName);
            if (clip == null) return;
            _voiceSource.clip = clip;
            _voiceSource.volume = 0.95f;
            _voiceSource.Play();
        }

        public void StopVoice()
        {
            if (_voiceSource != null && _voiceSource.isPlaying)
            {
                _voiceSource.Stop();
            }
        }

        private void Update()
        {
            // Ducking suave de musica y ambiente mientras Mateo o el narrador hablan
            bool voiceSpeaking = _voiceSource != null && _voiceSource.isPlaying;
            float targetMusic = voiceSpeaking ? _musicBaseVolume * 0.30f : _musicBaseVolume;
            float targetAmb = voiceSpeaking ? _ambBaseVolume * 0.40f : _ambBaseVolume;

            if (_musicSource != null)
            {
                _musicSource.volume = Mathf.MoveTowards(_musicSource.volume, targetMusic, Time.deltaTime * 1.2f);
            }
            if (_ambienceSource != null)
            {
                _ambienceSource.volume = Mathf.MoveTowards(_ambienceSource.volume, targetAmb, Time.deltaTime * 1.2f);
            }
        }

        private void OnAudioFilterRead(float[] data, int channels)
        {
            if (_sampleRate <= 0f || IsMuted) return;

            float clampedTension = TargetTension < 0f ? 0f : (TargetTension > 1f ? 1f : TargetTension);
            float volume = IsFishRunning ? (0.04f + clampedTension * 0.16f) : 0f;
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
