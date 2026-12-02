using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Asset-free juice for the gray-box: particle bursts, synthesized music-box chimes,
/// and a pop-up-book style "pop in" tween. Replace with authored assets later.
/// </summary>
public static class Fx
{
    static Material particleMaterial;
    static AudioSource audio;
    static readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        audio = null;
        clips.Clear();
    }

    // ---------- Particles ----------

    public static void Burst(Vector3 position, Color color, int count = 30)
    {
        var go = new GameObject("FxBurst");
        go.transform.position = position;
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = ps.main;
        main.loop = false;
        main.playOnAwake = false;
        main.duration = 1f;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.6f, 1.2f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(1.5f, 4f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.22f);
        main.startColor = new ParticleSystem.MinMaxGradient(color, Color.Lerp(color, Color.white, 0.6f));
        main.gravityModifier = 0.4f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;

        var emission = ps.emission;
        emission.rateOverTime = 0f;
        emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.2f;

        var fade = ps.colorOverLifetime;
        fade.enabled = true;
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                  new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
        fade.color = g;

        go.GetComponent<ParticleSystemRenderer>().sharedMaterial = ParticleMaterial();
        ps.Play();
        Object.Destroy(go, 2f);
    }

    static Material ParticleMaterial()
    {
        if (particleMaterial != null) return particleMaterial;

        // Soft round dot so particles aren't squares
        const int size = 32;
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(size / 2f - 0.5f, size / 2f - 0.5f)) / (size / 2f);
                float a = Mathf.Clamp01(1f - d);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a * a));
            }
        tex.Apply();

        var shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        if (shader != null)
        {
            particleMaterial = new Material(shader);
            particleMaterial.SetTexture("_BaseMap", tex);
            // Transparent, additive glow
            particleMaterial.SetFloat("_Surface", 1f);
            particleMaterial.SetFloat("_Blend", 2f);
            particleMaterial.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            particleMaterial.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.One);
            particleMaterial.SetFloat("_ZWrite", 0f);
            particleMaterial.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            particleMaterial.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
        }
        else
        {
            particleMaterial = new Material(Shader.Find("Sprites/Default")) { mainTexture = tex };
        }
        return particleMaterial;
    }

    // ---------- Audio ----------

    /// <summary>Play a music-box style arpeggio of the given frequencies (Hz).</summary>
    public static void Chime(params float[] notes) => Chime(0.12f, 0.6f, notes);

    public static void Chime(float noteSpacing, float volume, params float[] notes)
    {
        if (audio == null)
        {
            var go = new GameObject("FxAudio");
            Object.DontDestroyOnLoad(go);
            audio = go.AddComponent<AudioSource>();
            audio.playOnAwake = false;
            audio.spatialBlend = 0f;
        }

        string key = noteSpacing + ":" + string.Join(",", notes);
        if (!clips.TryGetValue(key, out var clip))
        {
            clip = Synthesize(notes, noteSpacing);
            clips[key] = clip;
        }
        audio.PlayOneShot(clip, volume);
    }

    static AudioClip Synthesize(float[] notes, float spacing)
    {
        const int rate = 44100;
        const float ring = 1.2f;
        int length = Mathf.CeilToInt((spacing * (notes.Length - 1) + ring) * rate);
        var data = new float[length];

        for (int n = 0; n < notes.Length; n++)
        {
            int start = Mathf.RoundToInt(n * spacing * rate);
            float f = notes[n];
            for (int i = 0; start + i < length && i < ring * rate; i++)
            {
                float t = i / (float)rate;
                float env = Mathf.Exp(-t * 4f) * Mathf.Min(1f, t * 400f); // fast attack, music-box decay
                float s = Mathf.Sin(2f * Mathf.PI * f * t) + 0.3f * Mathf.Sin(2f * Mathf.PI * f * 2f * t) + 0.1f * Mathf.Sin(2f * Mathf.PI * f * 3f * t);
                data[start + i] += s * env * 0.25f;
            }
        }

        var clip = AudioClip.Create("Chime", length, 1, rate, false);
        clip.SetData(data, 0);
        return clip;
    }

    // ---------- Tweens ----------

    /// <summary>Activate and grow a transform from nothing to its current scale with a springy overshoot.</summary>
    public static IEnumerator PopIn(Transform t, float duration, float delay = 0f)
    {
        Vector3 target = t.localScale;
        t.localScale = target * 0.01f;
        if (delay > 0f) yield return new WaitForSeconds(delay);
        t.gameObject.SetActive(true);

        for (float e = 0f; e < duration; e += Time.deltaTime)
        {
            t.localScale = target * Mathf.Max(0.01f, EaseOutBack(e / duration));
            yield return null;
        }
        t.localScale = target;
    }

    static float EaseOutBack(float x)
    {
        const float c1 = 1.70158f, c3 = c1 + 1f;
        return 1f + c3 * Mathf.Pow(x - 1f, 3f) + c1 * Mathf.Pow(x - 1f, 2f);
    }
}
