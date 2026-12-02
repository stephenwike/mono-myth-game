using UnityEngine;

/// <summary>
/// Base for anything that builds a playable level at runtime (the slice, sandboxes...).
/// Put one on a GameObject in a scene. If a scene has none, the Ember Isle slice is
/// built automatically, so pressing Play in an empty scene always gives you something.
/// Only one level builds per Play session.
/// </summary>
public abstract class LevelBootstrap : MonoBehaviour
{
    static bool built;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() => built = false;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void AutoBuild()
    {
        if (FindAnyObjectByType<LevelBootstrap>() == null)
            new GameObject("EmberIsleBootstrap").AddComponent<EmberIsleBootstrap>();
    }

    protected virtual void Awake()
    {
        if (built) { Destroy(gameObject); return; }
        built = true;
        Build();
        SaveSystem.OnLevelBuilt(this);
    }

    /// <summary>Can this level be saved? (The combat prototype opts out.)</summary>
    public virtual bool AllowSaving => true;

    /// <summary>Allow a fresh build after the scene reloads (sandbox reset).</summary>
    public static void AllowRebuild() => built = false;

    protected abstract void Build();
}
