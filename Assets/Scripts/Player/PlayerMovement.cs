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
    [SerializeField] private Transform groundCheck;
    [SerializeField] private LayerMask groundLayer;
    [SerializeField] private LayerMask platformLayer;
    public Vector2 groundCheckSize = new Vector2(0.5f, 0.5f);

    [Header("Wall Check")]
    [SerializeField] private Transform wallCheck;
    [SerializeField] private LayerMask wallLayer;
    public Vector2 wallCheckSize = new Vector2(0.5f, 0.5f);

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
    }

    void Update()
    {
        if (!IsOwner) return;
        if (isDashing) return; // the dash controls the velocity while it lasts

        player.linearVelocity = new Vector2(horizontalMovement * speed, player.linearVelocity.y);

        IsTouchingGround();
        IsTouchingPlatform();

        if (!IsTouchingPlatform())
        {
            myCollider2D.isTrigger = false;
        }
        if (IsTouchingWall())
        {
            WallSlide();
        }
        FlipCharacter();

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
        else if (IsTouchingGround() || IsTouchingPlatform() || IsTouchingWall())
        {
            numberOfJumps = 3;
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

    public bool IsTouchingGround()
    {
        if (groundCheck == null) return false;
        return Physics2D.OverlapBox(groundCheck.position, groundCheckSize, 0, groundLayer);
    }

    public bool IsTouchingPlatform()
    {
        if (groundCheck == null) return false;
        return Physics2D.OverlapBox(groundCheck.position, groundCheckSize, 0, platformLayer);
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

        if (myCollider2D != null)
        {
            if (IsTouchingPlatform())
            {
                if (context.performed)
                {
                    myCollider2D.isTrigger = true;
                }
            }
        }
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
        if (wallCheck == null) return false;
        return Physics2D.OverlapBox(wallCheck.position, wallCheckSize, 0, wallLayer);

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

        Gizmos.color = Color.red;
        if (groundCheck != null)
        {
            Gizmos.DrawWireCube(groundCheck.position, groundCheckSize);
        }
        Gizmos.color = Color.blue;
        if (wallCheck != null)
        {
            Gizmos.DrawWireCube(wallCheck.position, wallCheckSize);
        }
    }
}