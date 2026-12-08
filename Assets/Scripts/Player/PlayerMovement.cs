using System.Collections;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.InputSystem;
using Unity.Netcode;
using UnityEngine.Events;

public class PlayerMovement : NetworkBehaviour
{
    [SerializeField] private Rigidbody2D player;
    [SerializeField] private Collider2D myCollider2D;

    [Header("Player")]
    private float characterHeight;

    [Header("Movement")]
    private float horizontalMovement;
    public float speed = 5f;
    private bool isFacingRight = true;

    [Header("Jumping")]
    public float jumpingPower = 15f;
    public float fallingSpeed = 10f;
    private bool canFastFall;
    private byte numberOfJumps = 3;

    [Header("Ground Check")]
    [SerializeField] private LayerMask groundLayer;
    [SerializeField] private LayerMask platformLayer;
    // Thin box under the feet, computed from the collider (independent of the sprite)
    private const float feetCheckHeight = 0.1f;

    [Header("Wall Check")]
    [SerializeField] private LayerMask wallLayer;
    // Thin box in front of the player, computed from the collider (independent of the sprite)
    private const float wallCheckWidth = 0.1f;

    [Header("Wall Movement")]
    public float wallSlideSpeed = 2f;

    [Header("Crouching")]
    private float crouchingMultiplier = 0.5f;

    [Header("Dash")]
    public float dashSpeed = 20f;
    public float dashDuration = 0.3f;
    public float dashCooldown = 0.5f;
    private bool canDash = true;
    private bool isDashing;

    [Header("Animation")]
    private Animator animator;
    private float lastX;
    private float animSpeed;


    public override void OnNetworkSpawn()
    {
        base.OnNetworkSpawn();

        PlayerInput playerInput = GetComponent<PlayerInput>();
        if (playerInput == null) return;

        if (!IsOwner)
        {
            playerInput.enabled = false;
            return;
        }

        playerInput.enabled = true;
        playerInput.SwitchCurrentControlScheme("Keyboard&Mouse", Keyboard.current, Mouse.current);
        playerInput.SwitchCurrentActionMap("Player");
    }

    void Start()
    {
        if (myCollider2D == null)
        {
            myCollider2D = GetComponent<Collider2D>();
        }
        characterHeight = transform.lossyScale.y;

        animator = GetComponent<Animator>();
        lastX = transform.position.x;
    }

    void Update()
    {
        if (!IsOwner) return;
        if (isDashing) return; // the dash controls the velocity while it lasts

        // Refill jumps once actually landed (not on the frame we leave the ground)
        if ((IsTouchingGround() || IsTouchingPlatform() || IsTouchingWall()) && player.linearVelocity.y <= 0f)
        {
            numberOfJumps = 3;
        }

        player.linearVelocity = new Vector2(horizontalMovement * speed, player.linearVelocity.y);

        if (IsTouchingWall())
        {
            WallSlide();
        }
        FlipCharacter();

    }

    private void LateUpdate() 
    {
        if (animator == null || Time.deltaTime <= 0f) return;

        float rawSpeed = Mathf.Abs(transform.position.x - lastX) / Time.deltaTime;
        lastX = transform.position.x;

        animSpeed = Mathf.Lerp(animSpeed, rawSpeed, 15f * Time.deltaTime);
        animator.SetFloat("Speed", animSpeed);
    }

    public void Move(InputAction.CallbackContext context)
    {
        if (!IsOwner) return;
        horizontalMovement = context.ReadValue<Vector2>().x;
    }

    public void Jump(InputAction.CallbackContext context)
    {
        if (!IsOwner) return;

        if (context.performed && (numberOfJumps > 0))
        {
            player.linearVelocity = new Vector2(player.linearVelocity.x, jumpingPower);
            numberOfJumps--;
            canFastFall = true;
        }
    }

    public void Down(InputAction.CallbackContext context)
    {
        if (!IsOwner) return;

        if (!IsTouchingGround() && canFastFall)
        {
            if (context.performed)
            {
                player.linearVelocity = new Vector2(player.linearVelocity.x, -fallingSpeed);
            }
            else if (context.canceled)
            {
                player.linearVelocity = new Vector2(player.linearVelocity.x, -fallingSpeed * 0.6f);
                canFastFall = false;
            }
        }
    }

    public void Crouch(InputAction.CallbackContext context)
    {
        if (!IsOwner) return;

        if (context.performed)
        {
            transform.localScale = new Vector2(transform.localScale.x, transform.localScale.y * crouchingMultiplier);
            player.position = new Vector2(player.position.x, player.position.y - characterHeight / 2);
        }
        else if (context.canceled)
        {
            transform.localScale = new Vector2(transform.localScale.x, transform.localScale.y / crouchingMultiplier);
            player.position = new Vector2(player.position.x, player.position.y + characterHeight / 2);
        }
    }

    // Box under the feet: bottom of the collider, 90% of its width
    private void GetFeetBox(out Vector2 center, out Vector2 size)
    {
        Bounds b = myCollider2D.bounds;
        center = new Vector2(b.center.x, b.min.y);
        size = new Vector2(b.size.x * 0.9f, feetCheckHeight);
    }

    // Box in front of the player: side of the collider he is facing, 80% of its height
    private void GetWallBox(out Vector2 center, out Vector2 size)
    {
        Bounds b = myCollider2D.bounds;
        float x = isFacingRight ? b.max.x : b.min.x;
        center = new Vector2(x, b.center.y);
        size = new Vector2(wallCheckWidth, b.size.y * 0.8f);
    }

    public bool IsTouchingGround()
    {
        if (myCollider2D == null) return false;
        GetFeetBox(out Vector2 center, out Vector2 size);
        return Physics2D.OverlapBox(center, size, 0, groundLayer);
    }

    public bool IsTouchingPlatform()
    {
        if (myCollider2D == null) return false;
        GetFeetBox(out Vector2 center, out Vector2 size);
        return Physics2D.OverlapBox(center, size, 0, platformLayer);
    }

    public void FlipCharacter()
    {
        if ((isFacingRight && horizontalMovement < 0) || (!isFacingRight && horizontalMovement > 0))
        {
            isFacingRight = !isFacingRight;
            Vector3 ls = transform.localScale;
            ls.x = -ls.x;
            transform.localScale = ls;
        }
    }

    public void PhaseThroughPlatform(InputAction.CallbackContext context)
    {
        if (!IsOwner) return;
        if (!context.performed || myCollider2D == null) return;

        // Find the platform under the feet
        GetFeetBox(out Vector2 center, out Vector2 size);
        Collider2D platform = Physics2D.OverlapBox(center, size, 0, platformLayer);
        if (platform != null)
        {
            StartCoroutine(DropThroughRoutine(platform));
        }
    }

    private IEnumerator DropThroughRoutine(Collider2D platform)
    {
        // Ignore only this platform (not the ground or the other players)
        Physics2D.IgnoreCollision(myCollider2D, platform, true);

        // Give the player time to start falling into the platform
        yield return new WaitForSeconds(0.1f);

        // Wait until the whole body has left the platform before colliding again
        while (myCollider2D.bounds.Intersects(platform.bounds))
        {
            yield return null;
        }

        Physics2D.IgnoreCollision(myCollider2D, platform, false);
    }

    public void Dash(InputAction.CallbackContext context)
    {
        if (!IsOwner) return;

        if (context.performed && canDash && !isDashing && (IsTouchingGround() || IsTouchingPlatform()))
        {
            StartCoroutine(DashRoutine());
        }
    }

    private IEnumerator DashRoutine()
    {
        canDash = false;
        isDashing = true;

        float originalGravity = player.gravityScale;
        player.gravityScale = 0f;
        player.linearVelocity = new Vector2(horizontalMovement * dashSpeed, 0f);

        yield return new WaitForSeconds(dashDuration);

        player.gravityScale = originalGravity;
        player.linearVelocity = new Vector2(0f, player.linearVelocity.y);
        isDashing = false;

        yield return new WaitForSeconds(dashCooldown);
        canDash = true;
    }

    public bool IsTouchingWall()
    {
        if (myCollider2D == null) return false;
        GetWallBox(out Vector2 center, out Vector2 size);
        return Physics2D.OverlapBox(center, size, 0, wallLayer);
    }

    public void WallSlide()
    {
        if (!IsOwner) return;
        if (IsTouchingWall())
        {
            player.linearVelocity = new Vector2(player.linearVelocity.x, -wallSlideSpeed);
        }
        else
        {
            player.linearVelocity = new Vector2(player.linearVelocity.x, -fallingSpeed);
        }
    }

    private void OnDrawGizmosSelected()
    {
        //if (!IsOwner) return;

        if (myCollider2D == null) myCollider2D = GetComponent<Collider2D>();
        if (myCollider2D == null) return;

        Gizmos.color = Color.red;
        GetFeetBox(out Vector2 feetCenter, out Vector2 feetSize);
        Gizmos.DrawWireCube(feetCenter, feetSize);

        Gizmos.color = Color.blue;
        GetWallBox(out Vector2 wallCenter, out Vector2 wallSize);
        Gizmos.DrawWireCube(wallCenter, wallSize);
    }
}