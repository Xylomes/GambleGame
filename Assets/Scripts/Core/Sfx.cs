using System.Collections.Concurrent;
using System.Collections.Generic;
using UnityEngine;

// Sons du jeu, tous synthétisés par code (aucun fichier audio).
// Pour utiliser tes propres sons plus tard : remplace un AudioClip ici par un clip importé.
public class Sfx : MonoBehaviour
{
    public static Sfx I;
    const int SR = 44100;
    const string MuteKey = "sfx_muted";          // ancien bouton SON / MUET (remplacé par le volume des effets)
    const string SfxVolumeKey = "sfx_volume", MusicVolumeKey = "music_volume";

    readonly List<AudioSource> pool = new List<AudioSource>();
    AudioSource riser;
    int next;

    // Banque de sons
    readonly AudioClip[] tearGrains = new AudioClip[4];
    AudioClip tearBig, flip, whoosh, thud, click, error, ding, dust, boom, shimmer, riserClip;
    readonly AudioClip[] revealChimes = new AudioClip[RarityInfo.Count]; // un par rareté
    AudioClip hyperBlast, zap;                                         // Hyper Supernova
    AudioClip hit, swing, dodge, heal, ko, revive, power, victory, defeat, round;   // combat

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

    // Les sons sont fabriqués par code au lancement. Les AudioSources sont sur l'objet "Audio" de la scène :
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
        System.Threading.Tasks.Task.Run(() =>
        {
            try { Build(); }
            catch (System.Exception e) { Debug.LogException(e); }
        });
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
        if (ready.TryDequeue(out var make)) make();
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
        var s = I.pool[I.next];
        I.next = (I.next + 1) % I.pool.Count;
        s.clip = clip;
        s.volume = volume;
        s.pitch = pitch * (1f + Random.Range(-pitchRandom, pitchRandom));
        s.Play();
    }

    public static void TearGrain() { if (I) Play(I.tearGrains[Random.Range(0, I.tearGrains.Length)], 0.55f, 1f, 0.15f); }
    public static void TearBig() { if (I) { Play(I.tearBig, 1f); Play(I.boom, 0.5f, 1.4f); } }
    public static void Flip() { if (I) Play(I.flip, 0.7f, 1f, 0.1f); }
    public static void Whoosh(float pitch = 1f) { if (I) Play(I.whoosh, 0.5f, pitch, 0.1f); }
    public static void Thud() { if (I) Play(I.thud, 0.6f, 1f, 0.2f); }
    public static void Click() { if (I) Play(I.click, 0.45f, 1f, 0.08f); }
    public static void Error() { if (I) Play(I.error, 0.5f); }
    public static void Ding() { if (I) Play(I.ding, 0.55f); }
    public static void Step(int i) { if (I) Play(I.ding, 0.5f, 0.75f + 0.12f * i, 0f); }   // un cran du suspense, de plus en plus aigu
    public static void Dust() { if (I) Play(I.dust, 0.5f, 1f, 0.03f); }

    // Son de révélation : plus c'est rare, plus c'est le jackpot
    public static void Reveal(Rarity r, bool prismatic)
    {
        if (I == null) return;
        int k = (int)r;
        Play(I.revealChimes[k], 0.8f, 1f, 0f);
        if (k >= 2) Play(I.shimmer, 0.25f + 0.15f * k, 1f, 0.05f);
        if (k >= 3) Play(I.boom, 0.6f + 0.2f * (k - 3), 1f, 0f);
        if (prismatic) { Play(I.shimmer, 0.8f, 1.5f, 0f); Play(I.revealChimes[4], 0.5f, 1.5f, 0f); }
    }

    // Montée de tension pendant l'anticipation, calée sur sa durée
    public static void StartRiser(float duration, float volume)
    {
        if (I == null || I.riserClip == null || duration < 0.3f) return;
        I.riser.clip = I.riserClip;
        I.riser.volume = volume * I.volume;
        I.riser.pitch = Mathf.Clamp(I.riserClip.length / duration, 0.5f, 3f);
        I.riser.Play();
    }

    // Explosion de la transformation en Hyper Supernova : son unique (grondement qui plonge, éclairs,
    // accord de cristal bleu-blanc) + la fanfare Supernova jouée plus aiguë
    public static void Hyper()
    {
        if (!I) return;
        Play(I.hyperBlast, 1f, 1f, 0f);
        Play(I.revealChimes[4], 0.55f, 1.26f, 0f);
    }

    // Petit arc électrique (anomalie de la transformation Hyper)
    public static void Zap() { if (I) Play(I.zap, 0.35f, 1f, 0.25f); }

    // ---------- Combat ----------
    public static void Hit(bool enemy) { if (I) Play(I.hit, 0.7f, enemy ? 1.15f : 0.95f, 0.12f); }   // un coup (plus aigu sur l'adversaire)
    public static void Swing(bool enemy) { if (I) Play(I.swing, 0.45f, enemy ? 0.9f : 1.1f, 0.1f); } // la carte fonce
    public static void Dodge() { if (I) Play(I.dodge, 0.5f, 1f, 0.1f); }
    public static void Heal() { if (I) Play(I.heal, 0.5f, 1f, 0.05f); }
    public static void KO() { if (I) Play(I.ko, 0.8f, 1f, 0.08f); }
    public static void Revive() { if (I) Play(I.revive, 0.7f, 1f, 0f); }
    public static void Power() { if (I) Play(I.power, 0.85f, 1f, 0f); }      // pouvoir d'une Supernova
    public static void Round() { if (I) Play(I.round, 0.35f, 1f, 0.02f); }   // « MANCHE n »
    public static void Victory() { if (I) Play(I.victory, 0.85f, 1f, 0f); }
    public static void Defeat() { if (I) Play(I.defeat, 0.7f, 1f, 0f); }

    public static void StopRiser() { if (I) I.riser.Stop(); }

    // ---------- Synthèse ----------

    static readonly System.Random rng = new System.Random(1234);
    static float Noise() => (float)rng.NextDouble() * 2f - 1f;

    // Les calculs (0,8 s sur PC) se font sur un autre fil ; Unity ne crée les sons que sur le fil principal : un par image, dans Update
    readonly ConcurrentQueue<System.Action> ready = new ConcurrentQueue<System.Action>();

    void Clip(string name, float[] d, System.Action<AudioClip> keep)
    {
        float peak = 0.0001f;
        foreach (float v in d) peak = Mathf.Max(peak, Mathf.Abs(v));
        float g = 0.9f / peak;
        for (int i = 0; i < d.Length; i++) d[i] *= g;
        ready.Enqueue(() =>
        {
            var c = AudioClip.Create(name, d.Length, 1, SR, false);
            c.SetData(d, 0);
            keep(c);
        });
    }

    static float[] Buf(float seconds) => new float[Mathf.CeilToInt(seconds * SR)];

    // Note « cuivrée » (harmoniques qui s'éteignent plus vite que la fondamentale) : fanfares de combat
    static void AddBrass(float[] d, float start, float freq, float amp, float length)
    {
        int s0 = (int)(start * SR), n = (int)(length * SR);
        for (int i = s0; i < d.Length && i < s0 + n; i++)
        {
            float t = (i - s0) / (float)SR;
            float env = Mathf.Min(1f, t * 60f) * Mathf.Min(1f, (length - t) * 8f) * (0.8f + 0.2f * Mathf.Exp(-t * 6f));
            float w = 2f * Mathf.PI * freq * t * (1f + 0.003f * Mathf.Sin(2f * Mathf.PI * 5.5f * t));
            float bright = Mathf.Exp(-t * 2.5f);
            d[i] += amp * env * (Mathf.Sin(w) + (0.5f * Mathf.Sin(2f * w) + 0.3f * Mathf.Sin(3f * w) + 0.15f * Mathf.Sin(4f * w)) * (0.4f + 0.6f * bright));
        }
    }

    // Note de clochette (sinus + harmoniques, décroissance exponentielle)
    static void AddBell(float[] d, float start, float freq, float amp, float decay)
    {
        int s0 = (int)(start * SR);
        for (int i = s0; i < d.Length; i++)
        {
            float t = (i - s0) / (float)SR;
            float env = Mathf.Min(1f, t * 400f) * Mathf.Exp(-t * decay);
            if (env < 0.0005f && t > 0.05f) break;
            float w = 2f * Mathf.PI * freq * t;
            d[i] += amp * env * (Mathf.Sin(w) + 0.35f * Mathf.Sin(w * 2.01f) + 0.12f * Mathf.Sin(w * 3.02f) + 0.05f * Mathf.Sin(w * 4.2f));
        }
    }

    void Build()
    {
        // Petits craquements pendant qu'on déchire
        for (int k = 0; k < tearGrains.Length; k++)
        {
            int g = k;   // une variable par son
            var d = Buf(0.07f); float lp = 0f;
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)SR;
                float n = Noise(); lp += 0.25f * (n - lp);
                float crackle = rng.NextDouble() > 0.6 ? 1f : 0.25f;
                d[i] = (n - lp) * crackle * Mathf.Min(1f, t * 2000f) * Mathf.Exp(-t * (40f + g * 10f));
            }
            Clip("TearGrain" + g, d, c => tearGrains[g] = c);
        }

        // Grosse déchirure : suite de craquements + coup sourd
        {
            var d = Buf(0.5f); float lp = 0f, lp2 = 0f, chunk = 1f;
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)SR;
                if (i % 220 == 0) chunk = 0.2f + (float)rng.NextDouble();
                float n = Noise(); lp += 0.35f * (n - lp); lp2 += 0.05f * (n - lp2);
                float rip = (lp - lp2) * chunk * Mathf.Exp(-t * 5f) * Mathf.Min(1f, t * 300f);
                float whomp = Mathf.Sin(2f * Mathf.PI * 90f * t) * Mathf.Exp(-t * 18f) * 0.6f;
                d[i] = rip + whomp;
            }
            Clip("TearBig", d, c => tearBig = c);
        }

        // Retournement de carte : souffle court
        {
            var d = Buf(0.18f); float lp = 0f;
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)SR, k = t / 0.18f;
                float a = Mathf.Lerp(0.04f, 0.5f, k);
                float n = Noise(); lp += a * (n - lp);
                float env = Mathf.Pow(Mathf.Sin(Mathf.PI * k), 2f);
                float snap = k > 0.85f ? Mathf.Sin(2f * Mathf.PI * 1800f * t) * Mathf.Exp(-(t - 0.153f) * 200f) * 0.3f : 0f;
                d[i] = lp * env + snap;
            }
            Clip("Flip", d, c => flip = c);
        }

        // Whoosh : souffle qui monte puis redescend
        {
            var d = Buf(0.55f); float lp = 0f;
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)SR, k = t / 0.55f;
                float a = 0.02f + 0.15f * Mathf.Sin(Mathf.PI * k);
                float n = Noise(); lp += a * (n - lp);
                d[i] = lp * Mathf.Pow(Mathf.Sin(Mathf.PI * k), 1.5f);
            }
            Clip("Whoosh", d, c => whoosh = c);
        }

        // Petit choc quand une carte atterrit
        {
            var d = Buf(0.15f);
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)SR;
                float f = Mathf.Lerp(170f, 60f, t / 0.15f);
                d[i] = Mathf.Sin(2f * Mathf.PI * f * t) * Mathf.Exp(-t * 30f) + Noise() * Mathf.Exp(-t * 120f) * 0.2f;
            }
            Clip("Thud", d, c => thud = c);
        }

        // Clic de bouton : "pop"
        {
            var d = Buf(0.09f); float ph = 0f;
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)SR;
                ph += 2f * Mathf.PI * Mathf.Lerp(500f, 1100f, t / 0.09f) / SR;
                d[i] = Mathf.Sin(ph) * Mathf.Min(1f, t * 1500f) * Mathf.Exp(-t * 45f);
            }
            Clip("Click", d, c => click = c);
        }

        // Erreur : petit bourdon grave
        {
            var d = Buf(0.22f);
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)SR;
                float sq = Mathf.Sign(Mathf.Sin(2f * Mathf.PI * 140f * t)) * 0.5f + Mathf.Sin(2f * Mathf.PI * 147f * t) * 0.5f;
                d[i] = sq * Mathf.Min(1f, t * 300f) * Mathf.Exp(-t * 10f) * 0.6f;
            }
            Clip("Error", d, c => error = c);
        }

        // Ding (nouvelle carte) et pluie de poussière
        { var d = Buf(0.6f); AddBell(d, 0f, 1318f, 1f, 7f); AddBell(d, 0.08f, 1760f, 0.8f, 6f); Clip("Ding", d, c => ding = c); }
        { var d = Buf(0.5f); for (int k = 0; k < 6; k++) AddBell(d, k * 0.035f, 2093f + k * 220f, 0.5f, 18f); Clip("Dust", d, c => dust = c); }

        // Boom grave (gros impact)
        {
            var d = Buf(1f); float ph = 0f, lp = 0f;
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)SR;
                ph += 2f * Mathf.PI * Mathf.Lerp(110f, 35f, Mathf.Min(1f, t * 2f)) / SR;
                float n = Noise(); lp += 0.03f * (n - lp);
                d[i] = Mathf.Sin(ph) * Mathf.Exp(-t * 4f) + lp * 3f * Mathf.Exp(-t * 9f);
            }
            Clip("Boom", d, c => boom = c);
        }

        // Scintillement : plein de petites clochettes aiguës
        {
            var d = Buf(1.4f);
            for (int k = 0; k < 40; k++)
                AddBell(d, (float)rng.NextDouble() * 1.0f, 2500f + (float)rng.NextDouble() * 3000f, 0.15f + (float)rng.NextDouble() * 0.2f, 14f);
            Clip("Shimmer", d, c => shimmer = c);
        }

        // Montée de tension (2 s) : souffle + ton qui montent
        {
            var d = Buf(2f); float lp = 0f, ph = 0f;
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)SR, k = t / 2f;
                float n = Noise(); lp += Mathf.Lerp(0.02f, 0.4f, k) * (n - lp);
                ph += 2f * Mathf.PI * Mathf.Lerp(180f, 900f, k * k) / SR;
                float trem = 0.7f + 0.3f * Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(4f, 18f, k) * t);
                d[i] = (lp * 0.8f + Mathf.Sin(ph) * 0.35f) * k * k * trem;
            }
            Clip("Riser", d, c => riserClip = c);
        }

        BuildHyper();
        BuildBattle();

        // Révélations : arpèges en gamme pentatonique, de plus en plus longs selon la rareté
        float[] scale = { 523f, 587f, 659f, 784f, 880f, 1046f, 1175f, 1318f, 1568f, 1760f, 2093f };
        // Poussière : une seule note douce
        { var d = Buf(0.5f); AddBell(d, 0f, 784f, 0.7f, 9f); Clip("Reveal0", d, c => revealChimes[0] = c); }
        // Lunaire : deux notes
        { var d = Buf(0.7f); AddBell(d, 0f, 784f, 0.8f, 7f); AddBell(d, 0.09f, 1046f, 0.9f, 6f); Clip("Reveal1", d, c => revealChimes[1] = c); }
        // Stellaire : arpège + accord
        {
            var d = Buf(1.3f);
            int[] n = { 0, 2, 3, 5 };
            for (int k = 0; k < n.Length; k++) AddBell(d, k * 0.07f, scale[n[k]], 0.8f, 4.5f);
            AddBell(d, 0.3f, scale[5], 0.6f, 3f); AddBell(d, 0.3f, scale[7], 0.5f, 3f);
            Clip("Reveal2", d, c => revealChimes[2] = c);
        }
        // Nébuleuse : JACKPOT
        {
            var d = Buf(2.2f);
            for (int k = 0; k < 7; k++) AddBell(d, k * 0.06f, scale[k + 1], 0.75f, 4f);
            foreach (int k in new[] { 5, 7, 8 }) AddBell(d, 0.45f, scale[k], 0.55f, 1.8f);
            Clip("Reveal3", d, c => revealChimes[3] = c);
        }
        // Supernova : GROS JACKPOT (arpège montant, puis accord long et brillant)
        {
            var d = Buf(3.2f);
            for (int k = 0; k < scale.Length; k++) AddBell(d, k * 0.05f, scale[k], 0.7f, 3.5f);
            for (int k = 0; k < scale.Length; k++) AddBell(d, 0.6f + k * 0.04f, scale[scale.Length - 1 - k], 0.35f, 5f);
            foreach (int k in new[] { 0, 2, 3, 5, 7, 10 }) AddBell(d, 1.1f, scale[k], 0.5f, 1.2f);
            Clip("Reveal4", d, c => revealChimes[4] = c);
        }
    }

    // ---------- Hyper Supernova ----------
    void BuildHyper()
    {
        // Explosion : grondement qui plonge + crépitement électrique + « zip » qui descend + accord de cristal
        {
            var d = Buf(3.5f); float ph = 0f, phz = 0f, lp = 0f, hp = 0f, gate = 0f;
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)SR;
                ph += 2f * Mathf.PI * Mathf.Lerp(90f, 26f, Mathf.Min(1f, t * 1.2f)) / SR;
                float sub = Mathf.Sin(ph) * Mathf.Exp(-t * 1.6f) * 1.1f;
                float n = Noise(); lp += 0.5f * (n - lp); hp = n - lp;   // bruit aigu
                if (i % 300 == 0) gate = rng.NextDouble() < Mathf.Lerp(0.8f, 0.1f, Mathf.Min(1f, t / 1.4f)) ? 1f : 0f;
                float crackle = hp * gate * Mathf.Exp(-t * 2.2f) * 0.7f;
                phz += 2f * Mathf.PI * Mathf.Lerp(3200f, 180f, Mathf.Min(1f, t / 0.35f)) / SR;
                float zip = Mathf.Sin(phz + 3f * Mathf.Sin(phz * 0.5f)) * (t < 0.4f ? Mathf.Exp(-t * 5f) : 0f) * 0.35f;
                d[i] = sub + crackle + zip;
            }
            // cristal : accord de mi majeur très aigu, légèrement désaccordé (miroitement)
            foreach (float f in new[] { 1318.5f, 1661.2f, 1975.5f, 2637f, 3322.4f })
            {
                AddBell(d, 0.12f, f, 0.22f, 1.1f);
                AddBell(d, 0.12f, f * 1.004f, 0.18f, 1.3f);
            }
            Clip("HyperBlast", d, c => hyperBlast = c);
        }

        // Petit arc électrique
        {
            var d = Buf(0.16f); float lp = 0f, gate = 1f;
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)SR;
                if (i % 120 == 0) gate = rng.NextDouble() < 0.6 ? 1f : 0.1f;
                float n = Noise(); lp += 0.6f * (n - lp);
                float buzz = Mathf.Sign(Mathf.Sin(2f * Mathf.PI * 95f * t)) * 0.3f;
                d[i] = ((n - lp) + buzz) * gate * Mathf.Min(1f, t * 3000f) * Mathf.Exp(-t * 22f);
            }
            Clip("Zap", d, c => zap = c);
        }
    }

    // ---------- Combat ----------
    void BuildBattle()
    {
        // Coup : claquement + choc grave (punchy)
        {
            var d = Buf(0.25f); float ph = 0f, lp = 0f;
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)SR;
                ph += 2f * Mathf.PI * Mathf.Lerp(220f, 55f, Mathf.Min(1f, t / 0.12f)) / SR;
                float n = Noise(); lp += 0.3f * (n - lp);
                d[i] = Mathf.Sin(ph) * Mathf.Exp(-t * 22f) + lp * Mathf.Exp(-t * 60f) * 1.2f + (n - lp) * Mathf.Exp(-t * 140f) * 0.5f;
            }
            Clip("Hit", d, c => hit = c);
        }

        // Élan : souffle court qui monte
        {
            var d = Buf(0.22f); float lp = 0f;
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)SR, k = t / 0.22f;
                float n = Noise(); lp += Mathf.Lerp(0.05f, 0.3f, k) * (n - lp);
                d[i] = lp * Mathf.Sin(Mathf.PI * k) * Mathf.Sin(Mathf.PI * k);
            }
            Clip("Swing", d, c => swing = c);
        }

        // Esquive : « fwip » rapide et aigu
        {
            var d = Buf(0.18f); float lp = 0f, ph = 0f;
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)SR, k = t / 0.18f;
                float n = Noise(); lp += 0.35f * (n - lp);
                ph += 2f * Mathf.PI * Mathf.Lerp(600f, 2400f, k) / SR;
                d[i] = (lp * 0.7f + Mathf.Sin(ph) * 0.25f) * Mathf.Sin(Mathf.PI * k);
            }
            Clip("Dodge", d, c => dodge = c);
        }

        // Soin : 3 notes douces qui montent + souffle léger
        { var d = Buf(0.9f); AddBell(d, 0f, 784f, 0.6f, 5f); AddBell(d, 0.07f, 988f, 0.6f, 5f); AddBell(d, 0.14f, 1175f, 0.7f, 4f); Clip("Heal", d, c => heal = c); }

        // K.O. : craquement + ton qui tombe
        {
            var d = Buf(0.8f); float ph = 0f, lp = 0f;
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)SR;
                ph += 2f * Mathf.PI * Mathf.Lerp(420f, 70f, Mathf.Min(1f, t / 0.6f)) / SR;
                float n = Noise(); lp += 0.15f * (n - lp);
                float tone = (Mathf.Sin(ph) + 0.4f * Mathf.Sign(Mathf.Sin(ph))) * Mathf.Exp(-t * 3.5f) * 0.6f;
                float crunch = lp * Mathf.Exp(-t * 12f) * 2f;
                d[i] = tone + crunch;
            }
            Clip("KO", d, c => ko = c);
        }

        // Retour (comète de Halley) : glissando qui monte + clochette
        {
            var d = Buf(1.0f); float ph = 0f;
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)SR;
                ph += 2f * Mathf.PI * Mathf.Lerp(200f, 900f, Mathf.Min(1f, t / 0.4f)) / SR;
                d[i] = Mathf.Sin(ph) * Mathf.Min(1f, t * 50f) * (t < 0.45f ? 0.4f : 0.4f * Mathf.Exp(-(t - 0.45f) * 12f));
            }
            AddBell(d, 0.38f, 1318f, 0.8f, 4f); AddBell(d, 0.38f, 1975f, 0.5f, 4f);
            Clip("Revive", d, c => revive = c);
        }

        // Pouvoir de Supernova : montée qui explose en accord brillant
        {
            var d = Buf(2f); float ph = 0f, lp = 0f;
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)SR;
                float n = Noise(); lp += Mathf.Lerp(0.02f, 0.35f, Mathf.Min(1f, t / 0.45f)) * (n - lp);
                ph += 2f * Mathf.PI * Mathf.Lerp(150f, 600f, Mathf.Min(1f, t / 0.45f)) / SR;
                float swell = t < 0.45f ? (lp * 0.6f + Mathf.Sin(ph) * 0.3f) * (t / 0.45f) : 0f;
                float hitT = t - 0.45f;
                float impact = hitT > 0f ? Mathf.Sin(2f * Mathf.PI * 60f * hitT) * Mathf.Exp(-hitT * 6f) * 0.8f : 0f;
                d[i] = swell + impact;
            }
            foreach (float f in new[] { 523f, 659f, 784f, 1046f, 1318f }) AddBrass(d, 0.45f, f, 0.18f, 1.3f);
            for (int k = 0; k < 12; k++) AddBell(d, 0.45f + (float)rng.NextDouble() * 0.6f, 2000f + (float)rng.NextDouble() * 2500f, 0.12f, 9f);
            Clip("Power", d, c => power = c);
        }

        // Manche : petit gong
        { var d = Buf(0.8f); AddBell(d, 0f, 392f, 0.8f, 5f); AddBell(d, 0f, 588f, 0.3f, 7f); Clip("Round", d, c => round = c); }

        // Victoire : fanfare (do - mi - sol - do, puis accord tenu)
        {
            var d = Buf(2.4f);
            float[] notes = { 523f, 659f, 784f, 1046f };
            for (int k = 0; k < notes.Length; k++) AddBrass(d, k * 0.13f, notes[k], 0.55f, k < 3 ? 0.14f : 0.3f);
            foreach (float f in new[] { 523f, 659f, 784f, 1046f }) AddBrass(d, 0.62f, f, 0.32f, 1.5f);
            for (int k = 0; k < 10; k++) AddBell(d, 0.62f + k * 0.05f, 1568f + k * 150f, 0.15f, 6f);
            Clip("Victory", d, c => victory = c);
        }

        // Défaite : trois notes qui descendent, en mineur
        {
            var d = Buf(1.8f);
            float[] notes = { 440f, 392f, 330f };
            for (int k = 0; k < notes.Length; k++) AddBrass(d, k * 0.3f, notes[k] * 0.5f, 0.5f, k < 2 ? 0.28f : 1.1f);
            Clip("Defeat", d, c => defeat = c);
        }
    }
}
