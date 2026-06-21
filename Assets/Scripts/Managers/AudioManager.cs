using UnityEngine;

namespace Platformer.Audio
{
    /// <summary>
    /// Simple two-bus audio service (music + SFX) with master/category volumes
    /// driven by saved settings. Auto-creates its <see cref="AudioSource"/>s so it
    /// works whether placed in a scene or spawned by the bootstrap.
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

        private AudioSource _music;
        private AudioSource _sfx;

        private float _master = 0.9f;
        private float _musicVol = 0.7f;
        private float _sfxVol = 1f;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;

            _music = gameObject.AddComponent<AudioSource>();
            _music.loop = true;
            _music.playOnAwake = false;
            _sfx = gameObject.AddComponent<AudioSource>();
            _sfx.playOnAwake = false;
        }

        public void ApplyVolumes(float master, float music, float sfx)
        {
            _master = Mathf.Clamp01(master);
            _musicVol = Mathf.Clamp01(music);
            _sfxVol = Mathf.Clamp01(sfx);
            if (_music != null) _music.volume = _master * _musicVol;
        }

        public void PlayMusic(AudioClip clip, bool loop = true)
        {
            if (clip == null || _music == null) return;
            _music.clip = clip;
            _music.loop = loop;
            _music.volume = _master * _musicVol;
            _music.Play();
        }

        public void StopMusic()
        {
            if (_music != null) _music.Stop();
        }

        public void PlaySFX(AudioClip clip, float volumeScale = 1f)
        {
            if (clip == null || _sfx == null) return;
            _sfx.PlayOneShot(clip, volumeScale * _master * _sfxVol);
        }

        public void PlaySFXAtPoint(AudioClip clip, Vector3 position, float volumeScale = 1f)
        {
            if (clip == null) return;
            AudioSource.PlayClipAtPoint(clip, position, volumeScale * _master * _sfxVol);
        }
    }
}
