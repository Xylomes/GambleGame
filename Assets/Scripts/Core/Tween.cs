using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Courbes d'animation : t va de 0 à 1
public static class Ease
{
    public static float Linear(float t) => t;
    public static float InQuad(float t) => t * t;
    public static float OutQuad(float t) => 1f - (1f - t) * (1f - t);
    public static float InOutQuad(float t) => t < 0.5f ? 2f * t * t : 1f - Mathf.Pow(-2f * t + 2f, 2f) / 2f;
    public static float OutCubic(float t) => 1f - Mathf.Pow(1f - t, 3f);
    public static float OutBack(float t) { const float c1 = 1.70158f, c3 = c1 + 1f; return 1f + c3 * Mathf.Pow(t - 1f, 3f) + c1 * Mathf.Pow(t - 1f, 2f); }
    public static float InBack(float t) { const float c1 = 1.70158f, c3 = c1 + 1f; return c3 * t * t * t - c1 * t * t; }
    public static float OutElastic(float t)
    {
        if (t <= 0f) return 0f;
        if (t >= 1f) return 1f;
        const float c4 = 2f * Mathf.PI / 3f;
        return Mathf.Pow(2f, -10f * t) * Mathf.Sin((t * 10f - 0.75f) * c4) + 1f;
    }
}

// Mini système de tweens maison (sans plugin).
// Chaque objet a des "canaux" (échelle, position, rotation...) : un nouveau tween sur le même canal remplace l'ancien.
public class Tween : MonoBehaviour
{
    public const int ChScale = 0, ChMove = 1, ChRotate = 2, ChFade = 3, ChOther = 4;

    struct Entry { public Coroutine co; public int token; }
    static readonly Dictionary<(UnityEngine.Object, int), Entry> running = new Dictionary<(UnityEngine.Object, int), Entry>();
    static int nextToken;
    static Tween runner;

    static Tween Runner
    {
        get
        {
            if (runner == null)
            {
                var go = new GameObject("[Tween]");
                DontDestroyOnLoad(go);
                runner = go.AddComponent<Tween>();
            }
            return runner;
        }
    }

    public static Coroutine Run(UnityEngine.Object owner, int channel, float duration, Func<float, float> ease, Action<float> step, Action done = null, float delay = 0f)
    {
        bool hasOwner = owner != null;
        bool tracked = hasOwner && channel >= 0;
        var key = (owner, channel);
        if (tracked && running.TryGetValue(key, out var old) && old.co != null) Runner.StopCoroutine(old.co);
        int token = ++nextToken;
        var co = Runner.StartCoroutine(Routine(owner, hasOwner, tracked, key, token, duration, ease ?? Ease.OutQuad, step, done, delay));
        if (tracked) running[key] = new Entry { co = co, token = token };
        return co;
    }

    static IEnumerator Routine(UnityEngine.Object owner, bool hasOwner, bool tracked, (UnityEngine.Object, int) key, int token,
        float duration, Func<float, float> ease, Action<float> step, Action done, float delay)
    {
        float w = 0f;
        while (w < delay)
        {
            if (hasOwner && owner == null) yield break;
            w += Time.deltaTime;
            yield return null;
        }
        float t = 0f;
        while (t < duration)
        {
            if (hasOwner && owner == null) yield break;
            step(ease(t / duration));
            yield return null;
            t += Time.deltaTime;
        }
        if (hasOwner && owner == null) yield break;
        step(ease(1f));
        if (tracked && running.TryGetValue(key, out var e) && e.token == token) running.Remove(key);
        done?.Invoke();
    }

    // ---------- Raccourcis ----------

    public static Coroutine Scale(Transform t, float to, float d, Func<float, float> e = null, float delay = 0f, Action done = null)
        => Scale(t, Vector3.one * to, d, e, delay, done);

    public static Coroutine Scale(Transform t, Vector3 to, float d, Func<float, float> e = null, float delay = 0f, Action done = null)
    {
        Vector3 from = Vector3.zero; bool init = false;
        return Run(t, ChScale, d, e, k =>
        {
            if (!init) { from = t.localScale; init = true; }
            t.localScale = Vector3.LerpUnclamped(from, to, k);
        }, done, delay);
    }

    public static Coroutine Move(RectTransform t, Vector2 to, float d, Func<float, float> e = null, float delay = 0f, Action done = null)
    {
        Vector2 from = Vector2.zero; bool init = false;
        return Run(t, ChMove, d, e, k =>
        {
            if (!init) { from = t.anchoredPosition; init = true; }
            t.anchoredPosition = Vector2.LerpUnclamped(from, to, k);
        }, done, delay);
    }

    public static Coroutine Rotate(Transform t, float toZ, float d, Func<float, float> e = null, float delay = 0f, Action done = null)
    {
        float from = 0f; bool init = false;
        return Run(t, ChRotate, d, e, k =>
        {
            if (!init) { from = Mathf.DeltaAngle(0f, t.localEulerAngles.z); init = true; }
            t.localEulerAngles = new Vector3(0f, 0f, Mathf.LerpUnclamped(from, toZ, k));
        }, done, delay);
    }

    public static Coroutine Fade(CanvasGroup g, float to, float d, Func<float, float> e = null, float delay = 0f, Action done = null)
    {
        float from = 0f; bool init = false;
        return Run(g, ChFade, d, e, k =>
        {
            if (!init) { from = g.alpha; init = true; }
            g.alpha = Mathf.LerpUnclamped(from, to, k);
        }, done, delay);
    }

    public static Coroutine Fade(Graphic g, float to, float d, Func<float, float> e = null, float delay = 0f, Action done = null)
    {
        float from = 0f; bool init = false;
        return Run(g, ChFade, d, e, k =>
        {
            if (!init) { from = g.color.a; init = true; }
            var c = g.color; c.a = Mathf.LerpUnclamped(from, to, k); g.color = c;
        }, done, delay);
    }

    // Petit rebond d'échelle autour de baseScale
    public static Coroutine Punch(Transform t, float amount, float d, float baseScale = 1f)
        => Run(t, ChScale, d, Ease.Linear, k =>
            t.localScale = Vector3.one * baseScale * (1f + amount * Mathf.Sin(k * Mathf.PI * 3f) * (1f - k)));

    // Appelle "a" après "s" secondes (annulé si owner est détruit)
    public static Coroutine Delay(UnityEngine.Object owner, float s, Action a)
        => Run(owner, -1, s, Ease.Linear, _ => { }, a);
}
