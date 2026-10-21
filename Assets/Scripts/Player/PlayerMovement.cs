using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerMovement : MonoBehaviour
{

    [SerializeField] private Rigidbody2D player;
    [SerializeField] private Transform groundCheck;
    [SerializeField] private LayerMask groundLayer;

    [Header("Movement")]
    private float horizontalMovement;
    private float speed = 5;

    [Header("Jumping")]
    private float jumpingPower = 7.5f;

    [Header("Crouching")]
    private float crouchingMultiplier = 0.5f;

    void Start()
    {

    }

    // Update is called once per frame
    void Update()
    {
        player.linearVelocity = new Vector2(horizontalMovement * speed, player.linearVelocity.y);

        isTouchingGround();

    }

    public void move(InputAction.CallbackContext context)
    {
        horizontalMovement = context.ReadValue<Vector2>().x;
    }

    public void jump(InputAction.CallbackContext context)
    {
        if (isTouchingGround()) 
        { 
            if (context.performed)
            {
                player.linearVelocity = new Vector2(player.linearVelocity.x, jumpingPower);
            }
        }
    }

    public void down(InputAction.CallbackContext context)
    {
        if (!isTouchingGround())
        {
            if (context.performed)
            {
                player.linearVelocity = new Vector2(player.linearVelocity.x, -1 * jumpingPower);
            }
        }
    }

    public void crouch(InputAction.CallbackContext context)
    {
        if (context.performed && !isTouchingGround())
        {
            transform.localScale = new Vector2(transform.localScale.x, transform.localScale.y * crouchingMultiplier);
        }
        if (context.performed && isTouchingGround())
        {
            transform.localScale = new Vector2(transform.localScale.x, transform.localScale.y * crouchingMultiplier);
            player.position = new Vector2(player.position.x, player.position.y  - transform.localScale.y/2);
        }
        if (context.canceled)
        {
            transform.localScale = new Vector2(transform.localScale.x, transform.localScale.y / crouchingMultiplier);
        }
    }

    public bool isTouchingGround()
    {
        float boxWidth = transform.localScale.x - 0.2f;
        float boxHeight = 0.2f;
        Vector2 positionOfBox = new Vector2(transform.position.x, transform.position.y - transform.localScale.y / 2);
        Vector2 squareHitBox = new Vector2(boxWidth, boxHeight);
        return Physics2D.OverlapBox(positionOfBox, squareHitBox,0, groundLayer);
    }
















    private void OnDrawGizmos()
    {
        if (groundCheck == null) return;

        BoxCollider2D boxCol = GetComponent<BoxCollider2D>();
        if (boxCol != null)
        {
            // Taille de la boîte visuelle (prend en compte le scale du transform)
            float boxWidth = transform.localScale.x - 0.2f;
            float boxHeight = 0.2f;
            Vector2 squareHitBox = new Vector2(boxWidth, boxHeight);

            // Position exacte de la boîte de détection sous les pieds
            Vector2 positionOfBox = new Vector2(transform.position.x, transform.position.y - transform.localScale.y/2);

            // Couleur et dessin du Gizmo
            Gizmos.color = Color.green;
            Gizmos.DrawWireCube(positionOfBox, squareHitBox);
        }
    }
}
