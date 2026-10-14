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
    private float jumpingPower = 5;
    private const float HALF_JUMP_POWER = 0.5f;



    void Start()
    {

    }

    // Update is called once per frame
    void Update()
    {
        player.linearVelocity = new Vector2(horizontalMovement * speed, player.linearVelocity.y);

    }

    public void move(InputAction.CallbackContext context)
    {
        horizontalMovement = context.ReadValue<Vector2>().x;
    }

    public void jump(InputAction.CallbackContext context)
    {

        if (context.performed)
        {
            player.linearVelocity = new Vector2(player.linearVelocity.x, jumpingPower);
        }

        else if (context.canceled)
        {
            player.linearVelocity = new Vector2(player.linearVelocity.x, jumpingPower * HALF_JUMP_POWER);
        }

    }

    public bool isTouchingGround()
    {
        return false;
    }
}
