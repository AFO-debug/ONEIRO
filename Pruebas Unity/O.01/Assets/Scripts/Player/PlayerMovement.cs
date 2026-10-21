using UnityEngine;

// Controles tipo tanque: izquierda/derecha gira, arriba/abajo avanza o retrocede.
// Funcionan bien con cámaras fijas porque la dirección no depende de la cámara.
[RequireComponent(typeof(CharacterController))]
public class PlayerMovement : MonoBehaviour
{
    public float speed = 5f;
    public float turnSpeed = 180f;
    public float gravity = -20f;

    private CharacterController controller;
    private float verticalVelocity;

    void Start()
    {
        controller = GetComponent<CharacterController>();
    }

    void Update()
    {
        transform.Rotate(0, Input.GetAxis("Horizontal") * turnSpeed * Time.deltaTime, 0);

        // Pequeña fuerza hacia abajo en el suelo para que isGrounded sea estable en rampas
        if (controller.isGrounded && verticalVelocity < 0f)
        {
            verticalVelocity = -2f;
        }
        verticalVelocity += gravity * Time.deltaTime;

        Vector3 velocity = transform.forward * Input.GetAxis("Vertical") * speed;
        velocity.y = verticalVelocity;

        controller.Move(velocity * Time.deltaTime);
    }
}
