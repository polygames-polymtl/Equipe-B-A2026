using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.InputSystem;
using Unity.Netcode;

public class PlayerMovement : NetworkBehaviour
{
    [SerializeField] private Rigidbody2D player;
    [SerializeField] private Transform groundCheck;
    [SerializeField] private LayerMask groundLayer;

    [Header("Movement")]
    private float horizontalMovement;
    private float speed = 5;

    [Header("Jumping")]
    private float jumpingPower = 5;
    private const float HALF_JUMP_POWER = 0.5f;
    private bool isJumping;

    public override void OnNetworkSpawn()
    {
        if (!IsOwner)
        {
            return;
        }

        PlayerInput playerInput = GetComponent<PlayerInput>();

        playerInput.SwitchCurrentControlScheme(
            "Keyboard&Mouse",
            Keyboard.current,
            Mouse.current
        );

        playerInput.ActivateInput();
        playerInput.SwitchCurrentActionMap("Player");
    }

    void Update()
    {
        if (!IsOwner)
        {
            return;
        }

        player.linearVelocity =
            new Vector2(horizontalMovement * speed, player.linearVelocity.y);

        isTouchingGround();
    }

    public void move(InputAction.CallbackContext context)
    {
        if (!IsOwner)
        {
            return;
        }

        horizontalMovement = context.ReadValue<Vector2>().x;
    }

    public void jump(InputAction.CallbackContext context)
    {
        if (!IsOwner)
        {
            return;
        }

        if (isTouchingGround())
        {
            isJumping = true;

            if (context.performed)
            {
                player.linearVelocity =
                    new Vector2(player.linearVelocity.x, jumpingPower);

                isJumping = false;
            }
        }
        else if (!isTouchingGround() && player.linearVelocity.y > 0)
        {
            if (context.canceled)
            {
                player.linearVelocity =
                    new Vector2(player.linearVelocity.x, 0);
            }
        }
    }

    public bool isTouchingGround()
    {
        isJumping = false;

        float boxWidth = GetComponent<BoxCollider2D>().size.x;
        float boxHeight = 0.2f;

        Vector2 positionOfBox = new Vector2(
            groundCheck.position.x,
            groundCheck.position.y - GetComponent<BoxCollider2D>().size.y / 2
        );

        Vector2 squareHitBox = new Vector2(boxWidth, boxHeight);

        return Physics2D.OverlapBox(
            positionOfBox,
            squareHitBox,
            0,
            groundLayer
        );
    }

    // Uniquement pour visualiser la hitbox.
    // Peut être supprimé si vous n'en avez plus besoin.
    private void OnDrawGizmos()
    {
        if (groundCheck == null)
        {
            return;
        }

        BoxCollider2D boxCol = GetComponent<BoxCollider2D>();

        if (boxCol != null)
        {
            float boxWidth = boxCol.size.x;
            float boxHeight = 0.2f;
            Vector2 squareHitBox = new Vector2(boxWidth, boxHeight);

            Vector2 positionOfBox = new Vector2(
                groundCheck.position.x,
                groundCheck.position.y - boxCol.size.y / 2
            );

            Gizmos.color = Color.green;
            Gizmos.DrawWireCube(positionOfBox, squareHitBox);
        }
    }
}