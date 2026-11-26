using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;
public class PlayerHealth : NetworkBehaviour
{
    [SerializeField] private int maxHealth = 100;
    [SerializeField] private float barWidth = 1f;
    [SerializeField] private float barHeight = 0.12f;
    [SerializeField] private float barAboveHead = 0.3f;

    private NetworkVariable<int> health = new NetworkVariable<int>(100);

    public bool IsDead => health.Value <= 0;

    private Collider2D myCollider2D;
    private Transform bar;
    private Transform barFill;

    public override void OnNetworkSpawn()
    {
        myCollider2D = GetComponent<Collider2D>();
        CreateBar();

        if (IsServer) health.Value = maxHealth;

        health.OnValueChanged += OnHealthChanged;
        Refresh();
    }

    public override void OnNetworkDespawn()
    {
        health.OnValueChanged -= OnHealthChanged;
    }

    public override void OnDestroy()
    {
        if (bar != null) Destroy(bar.gameObject);
        base.OnDestroy();
    }

    public void TakeDamage(int amount)
    {
        if (!IsServer || IsDead) return;
        health.Value = Mathf.Max(0, health.Value - amount);
    }

    private void OnHealthChanged(int oldValue, int newValue)
    {
        Refresh();
    }

    private void Refresh()
    {
        float ratio = (float)health.Value / maxHealth;
        barFill.localScale = new Vector3(barWidth * ratio, barHeight, 1f);

        if (IsDead) Disappear();
    }

    private void Disappear()
    {
        GetComponent<SpriteRenderer>().enabled = false;
        myCollider2D.enabled = false;
        GetComponent<Rigidbody2D>().simulated = false;
        GetComponent<PlayerMovement>().enabled = false;

        PlayerInput input = GetComponent<PlayerInput>();
        if (input != null && IsOwner) input.enabled = false;

        bar.gameObject.SetActive(false);
    }

    private void LateUpdate()
    {
        if (bar == null || IsDead) return;
        Bounds b = myCollider2D.bounds;
        bar.position = new Vector3(b.center.x, b.max.y + barAboveHead, 0f);
    }

    private void CreateBar()
    {
        bar = new GameObject("HealthBar").transform;

        Transform background = CreateRect(Color.black, 10);
        background.localPosition = new Vector3(-barWidth / 2f, 0f, 0f);
        background.localScale = new Vector3(barWidth, barHeight, 1f);

        barFill = CreateRect(Color.green, 11);
        barFill.localPosition = new Vector3(-barWidth / 2f, 0f, 0f);
    }

    private Transform CreateRect(Color color, int sortingOrder)
    {
        GameObject go = new GameObject("Rect");
        go.transform.SetParent(bar, false);

        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        Texture2D tex = Texture2D.whiteTexture;
        sr.sprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0f, 0.5f), tex.width);
        sr.color = color;
        sr.sortingOrder = sortingOrder;

        return go.transform;
    }
}