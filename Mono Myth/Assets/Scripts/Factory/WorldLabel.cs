using UnityEngine;

/// <summary>
/// Floating text that follows an object and always faces the camera.
/// Not parented, so non-uniform scales on the owner don't skew the text.
/// Destroys itself when the thing it follows is gone.
/// </summary>
public class WorldLabel : MonoBehaviour
{
    public Transform follow;
    public Vector3 offset;
    public TextMesh Text { get; private set; }

    public static WorldLabel Create(Transform follow, Vector3 offset, float size = 0.03f, Color? color = null)
    {
        var go = new GameObject("Label: " + follow.name);
        var label = go.AddComponent<WorldLabel>();
        label.follow = follow;
        label.offset = offset;

        var tm = go.AddComponent<TextMesh>();
        tm.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        tm.GetComponent<MeshRenderer>().sharedMaterial = tm.font.material;
        tm.fontSize = 48;
        tm.characterSize = size;
        tm.anchor = TextAnchor.LowerCenter;
        tm.alignment = TextAlignment.Center;
        tm.color = color ?? Color.white;
        label.Text = tm;
        label.LateUpdate();
        return label;
    }

    public void Set(string text)
    {
        if (Text.text != text) Text.text = text;
    }

    void LateUpdate()
    {
        if (follow == null) { Destroy(gameObject); return; }
        transform.position = follow.position + offset;
        var cam = Camera.main;
        if (cam != null) transform.rotation = cam.transform.rotation;
    }
}
