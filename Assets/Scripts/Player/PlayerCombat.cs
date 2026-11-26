using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerCombat : NetworkBehaviour
{
    [SerializeField] private int damage = 10;
    [SerializeField] private float range = 1f;      
    [SerializeField] private float cooldown = 0.4f; 

    private Collider2D myCollider2D;
    private Animator animator;
    private PlayerHealth myHealth;
    private float lastAttackTime = -999f;

    private void Awake()
    {
        myCollider2D = GetComponent<Collider2D>();
        animator = GetComponent<Animator>();
        myHealth = GetComponent<PlayerHealth>();
    }

    public void Attack(InputAction.CallbackContext context)
    {
        if (!IsOwner || !context.performed) return;
        if (myHealth.IsDead) return;
        if (Time.time - lastAttackTime < cooldown) return;

        lastAttackTime = Time.time;
        bool facingRight = transform.localScale.x > 0;
        AttackRpc(facingRight);
    }

    [Rpc(SendTo.Server)]
    private void AttackRpc(bool facingRight)
    {
        if (myHealth.IsDead) return;

        Bounds b = myCollider2D.bounds;
        float x = facingRight ? b.max.x + range / 2f : b.min.x - range / 2f;
        Vector2 center = new Vector2(x, b.center.y);
        Vector2 size = new Vector2(range, b.size.y);

        foreach (Collider2D hit in Physics2D.OverlapBoxAll(center, size, 0f))
        {
            PlayerHealth target = hit.GetComponent<PlayerHealth>();
            if (target != null && target != myHealth)
            {
                target.TakeDamage(damage);
            }
        }

        PlayAttackAnimationRpc();
    }

    [Rpc(SendTo.ClientsAndHost)]
    private void PlayAttackAnimationRpc()
    {
        animator.SetTrigger("Attack");
    }
}