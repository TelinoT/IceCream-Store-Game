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
}

public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance;

    [Header("Sound List")]
    public Sound[] sounds;

    // Several sources, because changing the pitch of one also bends the sounds it is still playing
    private readonly AudioSource[] sfxSources = new AudioSource[8];
    private int nextSfxSource = 0;
    private AudioSource musicSource;
    private readonly Dictionary<string, AudioSource> loopSources = new Dictionary<string, AudioSource>();
    private readonly Dictionary<string, float> loopFades = new Dictionary<string, float>();
    private readonly HashSet<string> activeLoops = new HashSet<string>();
    private Sound music; // The song that should be playing, the old one fades out first
    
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

        // Initialize Sources
        for (int i = 0; i < sfxSources.Length; i++) sfxSources[i] = gameObject.AddComponent<AudioSource>();
        musicSource = gameObject.AddComponent<AudioSource>();
        musicSource.loop = true;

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

    private void Start()
    {
        PlayMusic("BackgroundMusic");
    }

    // pitchFactor lets a row of sounds climb up, like coins that are counted
    public void Play(string soundName, float pitchFactor = 1f)
    {
        if (soundDictionary.TryGetValue(soundName, out Sound s))
        {
            // 1. Pick a random clip from the array
            if (s.clips.Length == 0) return;
            AudioClip clip = s.clips[Random.Range(0, s.clips.Length)];

            AudioSource sfxSource = sfxSources[nextSfxSource];
            nextSfxSource = (nextSfxSource + 1) % sfxSources.Length;

            // 2. Randomize Pitch
            // Example: If Pitch is 1.0 and Variance is 0.1, random between 0.9 and 1.1
            sfxSource.pitch = (s.pitch + Random.Range(-s.pitchVariance, s.pitchVariance)) * pitchFactor;

            // 3. Randomize Volume
            sfxSource.volume = s.volume + Random.Range(-s.volumeVariance, s.volumeVariance);

            // 4. Play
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
            
            float target = activeLoops.Contains(loop.Key) ? soundDictionary[loop.Key].volume : 0f;
            loop.Value.volume = Mathf.MoveTowards(loop.Value.volume, target, loopFades[loop.Key] * Time.unscaledDeltaTime);
            if (target == 0f && loop.Value.volume == 0f) loop.Value.Stop();
        }
        FadeMusic();
    }
    
    // Optional: Play a loop (Background Noise)
    public void PlayMusic(string soundName)
    {
        if (soundDictionary.TryGetValue(soundName, out Sound s))
        {
            music = s;
        }
    }

    private void FadeMusic()
    {
        if (music == null) return;

        bool isRightSong = musicSource.clip == music.clips[0];
        float target = isRightSong ? music.volume : 0f;
        musicSource.volume = Mathf.MoveTowards(musicSource.volume, target, 0.06f * Time.unscaledDeltaTime);
        if (isRightSong || (musicSource.isPlaying && musicSource.volume > 0f)) return;

        musicSource.clip = music.clips[0];
        musicSource.volume = 0f;
        musicSource.Play();
    }
}