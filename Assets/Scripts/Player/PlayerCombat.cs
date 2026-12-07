using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

// Attaque de base (J).
// Le joueur demande à attaquer → l'hôte dit à tout le monde de jouer l'animation
// → sur la frame d'impact (Animation Event "OnAttackHit"), l'hôte applique les dégâts.
public class PlayerCombat : NetworkBehaviour
{
    [SerializeField] private int damage = 10;
    [SerializeField] private float range = 1f;      // portée devant le joueur
    // Nom du clip d'attaque : on ne peut pas réattaquer tant qu'il n'est pas fini
    [SerializeField] private string attackClipName = "attack";

    private Collider2D myCollider2D;
    private Animator animator;
    private PlayerHealth myHealth;
    private float attackDuration;     // durée du clip d'attaque (lue automatiquement)
    private float attackEndTime = -999f; // côté hôte : moment où l'attaque en cours se termine
    private bool attackFacingRight;   // côté hôte : direction de l'attaque en cours

    private void Awake()
    {
        myCollider2D = GetComponent<Collider2D>();
        animator = GetComponent<Animator>();
        myHealth = GetComponent<PlayerHealth>();

        // Retrouve le clip d'attaque dans l'Animator Controller pour connaître sa durée
        foreach (AnimationClip clip in animator.runtimeAnimatorController.animationClips)
        {
            if (clip.name == attackClipName) attackDuration = clip.length;
        }
        if (attackDuration <= 0f)
        {
            Debug.LogWarning($"PlayerCombat : clip '{attackClipName}' introuvable dans l'Animator");
        }
    }

    // Branché sur l'action "Attack" dans Player Input (Events → Player → Attack)
    public void Attack(InputAction.CallbackContext context)
    {
        if (!IsOwner || !context.performed) return;
        if (myHealth.IsDead) return;

        bool facingRight = transform.localScale.x > 0;
        AttackRpc(facingRight);
    }

    // Exécuté sur l'hôte : il refuse l'attaque si la précédente n'est pas finie,
    // sinon il retient la direction et lance l'animation chez tout le monde
    [Rpc(SendTo.Server)]
    private void AttackRpc(bool facingRight)
    {
        if (myHealth.IsDead) return;
        if (Time.time < attackEndTime) return; // l'attaque précédente joue encore

        attackEndTime = Time.time + attackDuration;
        attackFacingRight = facingRight;
        PlayAttackAnimationRpc();
    }

    // Exécuté chez tout le monde : jouer l'animation
    [Rpc(SendTo.ClientsAndHost)]
    private void PlayAttackAnimationRpc()
    {
        animator.SetTrigger("Attack");
    }

    // Appelée par l'Animation Event posé sur la frame d'impact de l'animation d'attaque.
    // L'animation joue chez tout le monde, mais seul l'hôte applique les dégâts.
    public void OnAttackHit()
    {
        if (!IsServer || myHealth.IsDead) return;

        // Zone d'attaque : juste devant le joueur
        Bounds b = myCollider2D.bounds;
        float x = attackFacingRight ? b.max.x + range / 2f : b.min.x - range / 2f;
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
    }
}