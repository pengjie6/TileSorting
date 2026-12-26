using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System;
namespace JewelPuzzleGame
{
    public class SoundManager : MonoBehaviour
    {
        [System.Serializable]
        public class NoteClipEntry
        {
            public string noteName;
            public AudioClip clip;
        }

        [System.Serializable]
        public class MelodyTune
        {
            public string tuneName;
            [Tooltip("Comma-separated notes. Example: G3,G3,A3,G3,C4,B3")]
            public string notes;
        }

        public static SoundManager Instance;

        [Header("Audio Sources")]
        [SerializeField] private AudioSource musicSource;
        [SerializeField] private AudioSource sfxSource;

        [Header("SFX")]
        [SerializeField] private AudioClip sfxUiClick;
        [SerializeField] private AudioClip sfxLevelComplete;
        [SerializeField] private AudioClip sfxLevelStart;
        [SerializeField] private AudioClip sfxGemPickUp;
        [SerializeField] private AudioClip sfxGemFillGrid;
        [SerializeField] private AudioClip sfxGemFillSlot;
        [SerializeField] private AudioClip sfxConfettiBurst;
        [SerializeField] private AudioClip sfxBroomBooster;
        [SerializeField] private AudioClip sfxMagicWandBooster;
        [SerializeField] private AudioClip sfxMagnetBooster;

        [SerializeField] private AudioClip sfxGemCompleteColorMatch;

        [Header("Volume")]
        [Range(0f, 1f)] public float musicVolume = 0.5f;
        [Range(0f, 1f)] public float sfxVolume = 1f;

        private void Awake()
        {
            if (Instance != null)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);

            GameData.MusicOn.AddListener(OnMusicToggle);
            GameData.VibrationOn.AddListener(OnVibrateToggle);
            ApplyInitialSettings();
        }
        private void OnDestroy()
        {
            if (Instance == this)
            {
                GameData.MusicOn.RemoveListener(OnMusicToggle);
            }
        }

        public void PlayMusic(AudioClip clip, bool loop = true)
        {
            if (!GameData.MusicOn.Value || clip == null)
                return;

            if (musicSource.clip == clip && musicSource.isPlaying)
                return;

            musicSource.clip = clip;
            musicSource.loop = loop;
            musicSource.volume = musicVolume;
            musicSource.Play();
        }

        public void StopMusic()
        {
            musicSource.Stop();
        }
        void OnMusicToggle(bool isOn)
        {
            if (!isOn)
                musicSource.Stop();
            else if (musicSource.clip != null)
                musicSource.Play();
        }
        void OnVibrateToggle(bool isOn)
        {
            GameData.VibrationOn.Value = isOn;
        }
        public void PlayWinVibrate()
        {
#if UNITY_IOS || UNITY_ANDROID

            if (GameData.VibrationOn.Value)
                Handheld.Vibrate();
#endif
        }

        public void PlaySFX(AudioClip clip)
        {
            if (!GameData.SfxOn.Value || clip == null)
                return;
            sfxSource.PlayOneShot(clip, sfxVolume);
        }
        public void PlayUIClickSFX()
        {
            PlaySFX(sfxUiClick);
        }

        public void PlayLevelCompleteSound()
        {
            PlaySFX(sfxLevelComplete);
            PlayWinVibrate();
        }
        public void PlayLevelStartSound()
        {
            PlaySFX(sfxLevelStart);
        }

        void ApplyInitialSettings()
        {
            musicSource.loop = true;
            musicSource.volume = musicVolume;
            sfxSource.volume = sfxVolume;
        }

        public void PlayGemPickUp()
        {
            PlaySFX(sfxGemPickUp);
        }
        public void PlayGemFillGrid()
        {
            PlaySFX(sfxGemFillGrid);
        }
        public void PlayGemFillSlot()
        {
            PlaySFX(sfxGemFillSlot);
        }
        public void PlayGemCompleteColorMatch()
        {
            PlaySFX(sfxGemCompleteColorMatch);
        }
        public void PlayConfettiBurst()
        {
            PlaySFX(sfxConfettiBurst);
        }
        public void PlayBroomBoosterSound()
        {
            PlaySFX(sfxBroomBooster);
        }
        public void PlayMagicWandBoosterSound()
        {
            PlaySFX(sfxMagicWandBooster);
        }
        public void PlayMagnetBoosterSound()
        {
            PlaySFX(sfxMagnetBooster);
        }
    }

}

