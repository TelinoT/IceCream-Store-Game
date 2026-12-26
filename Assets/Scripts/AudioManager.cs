using System;
using UnityEngine;
using System.Collections.Generic;
using Random = UnityEngine.Random;

[System.Serializable]
public class Sound
{
    public string name;           // The name you call in code (e.g., "Splat")
    public AudioClip[] clips;     // Drag your 3 variations here
    
    [Range(0f, 1f)]
    public float volume = 0.7f;
    
    [Range(0.1f, 3f)]
    public float pitch = 1f;

    [Header("Randomization")]
    [Range(0f, 0.5f)]
    public float pitchVariance = 0.1f; // How much the pitch wobbles (0.1 is subtle)
    [Range(0f, 0.5f)]
    public float volumeVariance = 0.1f; // How much volume changes
    public bool quietsMusic; // The music makes room for the big moments

    [System.NonSerialized] public int lastClip = -1;
}

[System.Serializable]
public class Song
{
    public string place; // "Day" or "Evening"
    public AudioClip clip;
    [Range(0f, 1f)]
    public float volume = 0.1f;
}

public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance;

    [Header("Sound List")]
    public Sound[] sounds;

    [Header("Music")]
    public Song[] songs;
    public Vector2 songPause = new Vector2(4f, 9f); // It's quiet for a moment before the next song
    public float songFadeTime = 2.5f;
    [Range(0f, 1f)]
    public float quietMusic = 0.45f; // While a big moment plays
    public float quietTime = 1.6f;

    // Several sources, because changing the pitch of one also bends the sounds it is still playing
    private readonly AudioSource[] sfxSources = new AudioSource[8];
    private int nextSfxSource = 0;
    private AudioSource musicSource;
    private readonly Dictionary<string, AudioSource> loopSources = new Dictionary<string, AudioSource>();
    private readonly Dictionary<string, float> loopFades = new Dictionary<string, float>();
    private readonly HashSet<string> activeLoops = new HashSet<string>();
    private string musicPlace; // Where the player is, an old song from somewhere else fades out first
    private Song song;
    private float nextSongTime, quietUntil;
    
    // From the settings, 1 = as loud as it was made
    public float SoundVolume
    {
        get => soundVolume;
        set => SaveVolume(SoundVolumeKey, soundVolume = value);
    }
    public float MusicVolume
    {
        get => musicVolume;
        set
        {
            SaveVolume(MusicVolumeKey, musicVolume = value);
            if (song != null && song.place == musicPlace) musicSource.volume = song.volume * value; // No slow fade here
        }
    }
    private float soundVolume = 1f, musicVolume = 1f;
    // Everything at once, the sliders keep their place
    public const string OffKey = "SoundOff";
    public bool IsOn
    {
        get => PlayerPrefs.GetInt(OffKey, 0) == 0;
        set
        {
            PlayerPrefs.SetInt(OffKey, value ? 0 : 1);
            PlayerPrefs.Save();
            AudioListener.volume = value ? 1f : 0f;
        }
    }
    private const string SoundVolumeKey = "SoundVolume";
    private const string MusicVolumeKey = "MusicVolume";
    
    // Fast lookup so we don't loop through the list every time
    private Dictionary<string, Sound> soundDictionary;

    void Awake()
    {
        // Singleton Setup
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject); // Keep audio between scenes
        }
        else
        {
            Destroy(gameObject);
            return;
        }

        AudioListener.volume = IsOn ? 1f : 0f;
        soundVolume = PlayerPrefs.GetFloat(SoundVolumeKey, 1f);
        musicVolume = PlayerPrefs.GetFloat(MusicVolumeKey, 1f);

        // Initialize Sources
        for (int i = 0; i < sfxSources.Length; i++) sfxSources[i] = gameObject.AddComponent<AudioSource>();
        musicSource = gameObject.AddComponent<AudioSource>();
        musicSource.priority = 0;

        // Build Dictionary
        soundDictionary = new Dictionary<string, Sound>();
        foreach (Sound s in sounds)
        {
            if (!soundDictionary.ContainsKey(s.name))
            {
                soundDictionary.Add(s.name, s);
            }
            else
            {
                Debug.LogWarning("Duplicate sound name found: " + s.name);
            }
        }
    }

    private void SaveVolume(string key, float value)
    {
        PlayerPrefs.SetFloat(key, value);
        PlayerPrefs.Save();
    }

    private void Start()
    {
        PlayMusic("Day");
    }

    // pitchFactor lets a row of sounds climb up, like coins that are counted
    public void Play(string soundName, float pitchFactor = 1f) => Play(soundName, pitchFactor, 0f);

    // Comes from the side where it happens
    public void PlayAt(string soundName, Vector3 position, float pitchFactor = 1f)
    {
        Vector3 view = Camera.main != null ? Camera.main.WorldToViewportPoint(position) : Vector3.zero;
        Play(soundName, pitchFactor, view.z > 0f ? Mathf.Clamp((view.x - 0.5f) * 1.2f, -0.6f, 0.6f) : 0f);
    }

    private void Play(string soundName, float pitchFactor, float side)
    {
        if (soundDictionary.TryGetValue(soundName, out Sound s))
        {
            // 1. Pick a random clip from the array
            if (s.clips.Length == 0) return;
            int index = Random.Range(0, s.clips.Length);
            if (index == s.lastClip) index = (index + 1) % s.clips.Length; // Never the same one twice in a row
            s.lastClip = index;
            AudioClip clip = s.clips[index];
            if (s.quietsMusic) quietUntil = Time.unscaledTime + quietTime;

            AudioSource sfxSource = sfxSources[nextSfxSource];
            nextSfxSource = (nextSfxSource + 1) % sfxSources.Length;

            // 2. Randomize Pitch
            // Example: If Pitch is 1.0 and Variance is 0.1, random between 0.9 and 1.1
            sfxSource.pitch = (s.pitch + Random.Range(-s.pitchVariance, s.pitchVariance)) * pitchFactor;

            // 3. Randomize Volume
            sfxSource.volume = (s.volume + Random.Range(-s.volumeVariance, s.volumeVariance)) * soundVolume;

            // 4. Play
            sfxSource.panStereo = side;
            sfxSource.PlayOneShot(clip);
        }
        else
        {
            Debug.LogWarning("Sound not found: " + soundName);
        }
    }
    
    // For sounds that last as long as the player does something. They fade in and out quickly.
    // Higher "fadeSpeed" = faster
    public void SetLoop(string soundName, bool isOn, float fadeSpeed = 6f)
    {
        loopFades[soundName] = fadeSpeed;
        if (!isOn)
        {
            activeLoops.Remove(soundName);
            return;
        }
        if (!activeLoops.Add(soundName) || !soundDictionary.TryGetValue(soundName, out Sound s)) return;

        if (!loopSources.TryGetValue(soundName, out AudioSource source))
        {
            source = gameObject.AddComponent<AudioSource>();
            source.loop = true;
            source.volume = 0f;
            source.clip = s.clips[0];
            source.time = Random.Range(0f, source.clip.length * 0.9f);
            source.pitch = s.pitch;
            loopSources.Add(soundName, source);
        }
        if (!source.isPlaying) source.Play();
    }

    void Update()
    {
        foreach (KeyValuePair<string, AudioSource> loop in loopSources)
        {
            if (!loop.Value.isPlaying) continue;
            
            float target = activeLoops.Contains(loop.Key) ? soundDictionary[loop.Key].volume * soundVolume : 0f;
            loop.Value.volume = Mathf.MoveTowards(loop.Value.volume, target, loopFades[loop.Key] * Time.unscaledDeltaTime);
            if (!activeLoops.Contains(loop.Key) && loop.Value.volume == 0f) loop.Value.Stop(); // Muted ones go on
        }
        FadeMusic();
    }
    
    // Plays the songs of this place one after the other
    public void PlayMusic(string place)
    {
        if (musicPlace == place) return;
        musicPlace = place;
        nextSongTime = 0f;
    }

    private void FadeMusic()
    {
        if (song != null && musicSource.isPlaying)
        {
            bool isEnding = song.place != musicPlace || musicSource.time > song.clip.length - songFadeTime;
            float target = isEnding ? 0f : song.volume * musicVolume * (Time.unscaledTime < quietUntil ? quietMusic : 1f);
            float fadeTime = Time.unscaledTime < quietUntil ? 0.5f : songFadeTime;
            musicSource.volume = Mathf.MoveTowards(musicSource.volume, target, song.volume / fadeTime * Time.unscaledDeltaTime);
            if (song.place == musicPlace || musicSource.volume > 0f) return;

            musicSource.Stop();
        }
        else if (song != null && song.place == musicPlace && nextSongTime == 0f)
        {
            nextSongTime = Time.unscaledTime + Random.Range(songPause.x, songPause.y);
        }
        if (Time.unscaledTime >= nextSongTime) StartNextSong();
    }

    private void StartNextSong()
    {
        List<Song> choices = new List<Song>();
        foreach (Song other in songs)
        {
            if (other.place == musicPlace && other != song) choices.Add(other);
        }
        if (choices.Count == 0) return;

        song = choices[Random.Range(0, choices.Count)];
        nextSongTime = 0f;
        musicSource.clip = song.clip;
        musicSource.volume = 0f;
        musicSource.Play();
    }
}
