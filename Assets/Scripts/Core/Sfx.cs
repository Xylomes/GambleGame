using System.Collections.Generic;
using UnityEngine;

// Sons du jeu : fichiers de Assets/Audio/Sfx, réglés dans l'Inspector (objet Audio). Fabriqués par Tools/Sons/make.py, accordés à la musique (ré majeur).
// Le bon volume est déjà dans chaque fichier. Les sons à notes se jouent sans hauteur au hasard, sinon ils sonnent faux avec la musique.
public class Sfx : MonoBehaviour
{
    public static Sfx I;
    const int SR = 44100;
    const string MuteKey = "sfx_muted";          // ancien bouton SON / MUET (remplacé par le volume des effets)
    const string SfxVolumeKey = "sfx_volume", MusicVolumeKey = "music_volume";

    readonly List<AudioSource> pool = new List<AudioSource>();
    AudioSource riser;
    int next;

    [Header("Menus et boosters (ambiance Cristal)")]
    [SerializeField] AudioClip click;
    [SerializeField] AudioClip whoosh, ding, error, dust, slash, open, flip, riserClip, step, prism, zap, hyper, supernova;
    [SerializeField] AudioClip[] reveals = new AudioClip[RarityInfo.Count];   // un par rareté
    [Header("Combats (ambiance Cinéma)")]
    [SerializeField] AudioClip thud;
    [SerializeField] AudioClip power, ko, victory, defeat, combatWhoosh, combatDing, combatFlip, combatStep;

    // Volume des effets sonores (0..1), réglé dans l'écran Réglages. Appliqué à chaque son joué.
    public static float Volume
    {
        get => PlayerPrefs.GetFloat(SfxVolumeKey, PlayerPrefs.GetInt(MuteKey, 0) == 1 ? 0f : 1f);
        set { PlayerPrefs.SetFloat(SfxVolumeKey, Mathf.Clamp01(value)); PlayerPrefs.Save(); }
    }

    // Volume de la musique (0..1), réglé dans l'écran Réglages. Appliqué tout de suite à la musique qui joue.
    public static float MusicVolume
    {
        get => PlayerPrefs.GetFloat(MusicVolumeKey, 0.7f);
        set { PlayerPrefs.SetFloat(MusicVolumeKey, Mathf.Clamp01(value)); PlayerPrefs.Save(); if (I) I.ApplyMusicVolume(); }
    }

    // Les AudioSources sont sur l'objet "Audio" de la scène :
    // les 12 premières servent aux bruitages, "riser" (réglé dans l'Inspector) à la montée de tension.
    [SerializeField] AudioSource riserSource;

    [Header("Musique de fond (objet Audio/Music : AudioSource en boucle, clip réglé dans l'Inspector)")]
    [SerializeField] AudioSource musicSource;
    [Tooltip("Volume de la musique quand le curseur est à 100 %")]
    [SerializeField] float musicMaxVolume = 0.45f;
    [Tooltip("La musique baisse pendant les grosses révélations (0 = coupée, 1 = pas de changement)")]
    [SerializeField] float musicDuck = 0.35f;
    float duckTarget = 1f, duck = 1f;

    void Awake()
    {
        I = this;
        foreach (var s in GetComponents<AudioSource>())
            if (s != riserSource) { s.playOnAwake = false; pool.Add(s); }
        if (pool.Count == 0) pool.Add(gameObject.AddComponent<AudioSource>());
        riser = riserSource != null ? riserSource : gameObject.AddComponent<AudioSource>();
        riser.playOnAwake = false;
        AudioListener.volume = 1f;   // (l'ancien bouton MUET coupait tout ici)
        volume = Volume;
        if (musicSource != null)
        {
            musicSource.loop = true;
            ApplyMusicVolume();
            musicSource.Play();
        }
    }

    void ApplyMusicVolume()
    {
        if (musicSource != null) musicSource.volume = MusicVolume * musicMaxVolume * duck;
    }

    // Baisse la musique (révélation épique, transformation Hyper) ; false = elle remonte doucement
    public static void DuckMusic(bool on) { if (I) I.duckTarget = on ? I.musicDuck : 1f; }

    void Update()
    {
        if (riserFade > 0f)
        {
            riser.volume = Mathf.MoveTowards(riser.volume, 0f, Time.unscaledDeltaTime * riserFade);
            if (riser.volume <= 0f) { riserFade = 0f; riser.Stop(); }
        }
        if (Mathf.Approximately(duck, duckTarget)) return;
        duck = Mathf.MoveTowards(duck, duckTarget, Time.unscaledDeltaTime * (duckTarget < duck ? 1.5f : 0.4f));
        ApplyMusicVolume();
    }

    // ---------- API ----------

    float volume = 1f;   // copie de Volume (pas de lecture de PlayerPrefs à chaque son)
    public static void SetVolume(float v) { Volume = v; if (I) { I.volume = Volume; I.riser.volume = Mathf.Min(I.riser.volume, I.volume); } }

    public static void Play(AudioClip clip, float volume = 1f, float pitch = 1f, float pitchRandom = 0.05f)
    {
        if (I == null || clip == null) return;
        volume *= I.volume;
        if (volume <= 0f) return;
        for (int i = 1; i < I.pool.Count && I.pool[I.next].isPlaying; i++) I.next = (I.next + 1) % I.pool.Count;   // une source libre, pour ne pas couper la fin d'un autre son
        var s = I.pool[I.next];
        I.next = (I.next + 1) % I.pool.Count;
        s.clip = clip;
        s.volume = volume;
        s.pitch = pitch * (1f + Random.Range(-pitchRandom, pitchRandom));
        s.Play();
    }

    public static void TearGrain() { if (I) Play(I.click, 0.5f, 1f, 0.3f); }   // scène d'essai TestOuverture seulement
    public static void Slash() { if (I) Play(I.slash); }   // coup de lame
    public static void TearBig() { if (I) Play(I.open); }  // le booster s'ouvre
    public static void Flip() { if (I) Play(I.flip); }
    public static void Whoosh(float pitch = 1f) { if (I) Play(I.whoosh, 1f, pitch); }
    public static void Click() { if (I) Play(I.click); }
    public static void Error() { if (I) Play(I.error, 1f, 1f, 0f); }
    public static void Ding() { if (I) Play(I.ding, 1f, 1f, 0f); }
    public static void Step(int i) { if (I) Play(I.step, 1f, StepPitch(i), 0f); }   // un cran du suspense, de plus en plus aigu
    public static void Dust() { if (I) Play(I.dust, 1f, 1f, 0f); }

    static readonly int[] StepNotes = { 0, 2, 4, 7, 9, 12 };   // en demi-tons, dans la gamme de la musique
    static float StepPitch(int i) => Mathf.Pow(2f, StepNotes[Mathf.Clamp(i, 0, StepNotes.Length - 1)] / 12f);

    // Son de révélation : plus c'est rare, plus c'est le jackpot
    public static void Reveal(Rarity r, bool prismatic, float volume = 1f)
    {
        if (I == null) return;
        Play(I.reveals[(int)r], volume, 1f, 0f);
        if (prismatic) Play(I.prism, 1f, 1f, 0f);
    }

    // Montée de tension pendant l'anticipation, calée sur sa durée
    public static void StartRiser(float duration, float volume)
    {
        if (I == null || I.riserClip == null || duration < 0.3f) return;
        I.riserFade = 0f;
        I.riser.clip = I.riserClip;
        I.riser.volume = volume * I.volume;
        I.riser.pitch = Mathf.Clamp(I.riserClip.length / duration, 0.5f, 3f);
        I.riser.Play();
    }

    public static void Hyper() { if (I) Play(I.hyper, 1f, 1f, 0f); }   // transformation en Hyper Supernova
    public static void Zap() { if (I) Play(I.zap, 0.6f, 1f, 0.25f); }  // petit arc électrique (anomalie de la transformation Hyper)

    // ---------- Combat ----------
    public static void Thud() { if (I) Play(I.thud, 1f, 1f, 0.1f); }   // une carte se pose
    public static void CombatWhoosh(float pitch = 1f) { if (I) Play(I.combatWhoosh, 1f, pitch); }
    public static void CombatDing() { if (I) Play(I.combatDing, 1f, 1f, 0f); }
    public static void CombatFlip() { if (I) Play(I.combatFlip); }
    public static void CombatStep(int i) { if (I) Play(I.combatStep, 1f, StepPitch(i), 0f); }   // les lieux annoncent leur gagnant un par un
    public static void KO() { if (I) Play(I.ko); }
    public static void Power() { if (I) Play(I.power, 1f, 1f, 0f); }      // Supernova posée ou pouvoir, boss annoncé
    public static void Victory() { if (I) Play(I.victory, 1f, 1f, 0f); }
    public static void Defeat() { if (I) Play(I.defeat, 1f, 1f, 0f); }

    public static void StopRiser() { if (I) { I.riserFade = 0f; I.riser.Stop(); } }

    // Création d'une Supernova : une seule piste, calée sur la vidéo (Tools/Sons/make.py, « supernova »)
    float riserFade;   // volume perdu par seconde (0 = pas de fondu)
    public static void StartSupernova()
    {
        if (I == null || I.supernova == null) return;
        I.riserFade = 0f;
        I.riser.clip = I.supernova;
        I.riser.volume = I.volume;
        I.riser.pitch = 1f;
        I.riser.Play();
    }
    public static void FadeRiser(float seconds) { if (I && I.riser.isPlaying) I.riserFade = Mathf.Max(0.01f, I.riser.volume) / seconds; }   // sans coupure sèche
}
