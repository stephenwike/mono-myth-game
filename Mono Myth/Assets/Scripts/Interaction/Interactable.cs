using UnityEngine;

/// <summary>
/// Anything the player can press Interact on. The player passes in the active
/// Glimmer (may be null); the target decides whether that Glimmer can help.
/// Needs a Collider so the player's reach check can find it.
/// </summary>
public abstract class Interactable : MonoBehaviour
{
    /// <summary>
    /// Text to show when in reach, or null to be ignored entirely.
    /// Set canUse=false to show a hint (e.g. "needs a fire Glimmer") without acting.
    /// </summary>
    public abstract string GetPrompt(Glimmer active, out bool canUse);

    public abstract void Interact(Glimmer active);

    /// <summary>
    /// Optional second action on [X] / North (e.g. assign a worker, kindle a Glimmer).
    /// Return null if there is none.
    /// </summary>
    public virtual string GetSecondaryPrompt(Glimmer active, out bool canUse) { canUse = false; return null; }

    public virtual void InteractSecondary(Glimmer active) { }

    /// <summary>Helper: standard prompt for actions that need a specific element.</summary>
    protected static string NeedsElement(Glimmer active, Element element, string verb, out bool canUse)
    {
        canUse = active != null && active.element == element;
        return canUse
            ? $"[E] {active.glimmerName}: {verb}"
            : $"{verb} (needs a {element} Glimmer — [Q] to switch)";
    }
}
