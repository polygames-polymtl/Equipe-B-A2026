using UnityEngine;

[RequireComponent(typeof(BoxCollider2D))]
public class PlayArea : MonoBehaviour
{
    public static PlayArea Instance { get; private set; }

    private Rect bounds;

    void Awake()
    {
        Instance = this;

        BoxCollider2D box = GetComponent<BoxCollider2D>();
        Vector2 center = transform.TransformPoint(box.offset);
        Vector2 size = Vector2.Scale(box.size, transform.lossyScale);
        bounds = new Rect(center - size / 2f, size);

        box.enabled = false;
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    public bool Contains(Vector2 position) => bounds.Contains(position);
}