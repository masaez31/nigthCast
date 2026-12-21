namespace NightCast.Core.Events
{
    public readonly struct PlaySfxEvent : IGameEvent
    {
        public readonly string ClipName;
        public readonly float VolumeScale;
        public readonly float Pitch;

        public PlaySfxEvent(string clipName, float volumeScale = 1.0f, float pitch = 1.0f)
        {
            ClipName = clipName;
            VolumeScale = volumeScale;
            Pitch = pitch;
        }
    }

    public readonly struct PlayMusicEvent : IGameEvent
    {
        public readonly string ClipName;
        public readonly float Volume;

        public PlayMusicEvent(string clipName, float volume = 0.26f)
        {
            ClipName = clipName;
            Volume = volume;
        }
    }

    public readonly struct PlayAmbienceEvent : IGameEvent
    {
        public readonly string ClipName;
        public readonly float Volume;

        public PlayAmbienceEvent(string clipName, float volume = 0.22f)
        {
            ClipName = clipName;
            Volume = volume;
        }
    }

    public readonly struct PlayVoiceEvent : IGameEvent
    {
        public readonly string ClipName;

        public PlayVoiceEvent(string clipName)
        {
            ClipName = clipName;
        }
    }

    public readonly struct StopVoiceEvent : IGameEvent { }

    public readonly struct AudioMuteChangedEvent : IGameEvent
    {
        public readonly bool IsMuted;

        public AudioMuteChangedEvent(bool isMuted)
        {
            IsMuted = isMuted;
        }
    }

    public readonly struct AudioVolumeChangedEvent : IGameEvent
    {
        public readonly float MusicVolume;
        public readonly float SfxVolume;

        public AudioVolumeChangedEvent(float musicVolume, float sfxVolume)
        {
            MusicVolume = musicVolume;
            SfxVolume = sfxVolume;
        }
    }

    public readonly struct TensionAudioEvent : IGameEvent
    {
        public readonly float NormalizedTension;
        public readonly bool IsFishRunning;

        public TensionAudioEvent(float normalizedTension, bool isFishRunning)
        {
            NormalizedTension = normalizedTension;
            IsFishRunning = isFishRunning;
        }
    }

    public readonly struct ScreenShakeEvent : IGameEvent
    {
        public readonly float Duration;
        public readonly float Magnitude;

        public ScreenShakeEvent(float duration, float magnitude)
        {
            Duration = duration;
            Magnitude = magnitude;
        }
    }

    public readonly struct LightningFlashEvent : IGameEvent { }

    public readonly struct RainStateChangedEvent : IGameEvent
    {
        public readonly bool Active;

        public RainStateChangedEvent(bool active)
        {
            Active = active;
        }
    }

    public readonly struct SaveRequestedEvent : IGameEvent
    {
        public readonly bool Immediate;

        public SaveRequestedEvent(bool immediate = false)
        {
            Immediate = immediate;
        }
    }
}
