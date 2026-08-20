using UnityEngine;

public class PlayerMovement : MonoBehaviour
{
    public float moveSpeed = 5f;
    public float gravity = -9.81f;

    public static bool canMove = true;

    private CharacterController controller;
    private Vector3 velocity;

    void Start()
    {
        controller = GetComponent<CharacterController>();
        canMove = true;
    }

    void Update()
    {
        if (!canMove)
        {
            // Reset velocity gravity while frozen
            velocity.y = -2f;
            return;
        }
        float horizontal = Input.GetAxis("Horizontal");
        float vertical = Input.GetAxis("Vertical");

        Vector3 move = transform.right * horizontal + transform.forward * vertical;

        // Sprint
        float currentSpeed = moveSpeed;

        if (Input.GetKey(KeyCode.LeftShift))
        {
            currentSpeed = moveSpeed * 1.5f;
        }

        controller.Move(move * currentSpeed * Time.deltaTime);

       if (controller.isGrounded && velocity.y < 0)
{
    velocity.y = -2f;
}

velocity.y += gravity * Time.deltaTime;
controller.Move(velocity * Time.deltaTime);
    }
}