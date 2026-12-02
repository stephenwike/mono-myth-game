using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Three-quarter controller using the new Input System.
/// Expects the default InputSystem_Actions asset (Player/Move and Player/Interact).
/// </summary>
[RequireComponent(typeof(CharacterController))]
[RequireComponent(typeof(PlayerInput))]
public class SimpleIslandController : MonoBehaviour
{
    public float speed = 5f;
    public float gravity = -9.81f;
    public Transform cameraTransform;

    private CharacterController controller;
    private Vector3 velocity;
    private Vector2 moveInput;
    private bool interactPressed;

    void Awake()
    {
        controller = GetComponent<CharacterController>();
        if (cameraTransform == null && Camera.main != null)
            cameraTransform = Camera.main.transform;
    }

    // Called by PlayerInput (Send Messages or Unity Events)
    public void OnMove(InputValue value)
    {
        moveInput = value.Get<Vector2>();
    }

    public void OnInteract(InputValue value)
    {
        if (value.isPressed)
            interactPressed = true;
    }

    void Update()
    {
        if (controller.isGrounded && velocity.y < 0)
            velocity.y = -2f;

        Vector3 move = Vector3.zero;
        if (cameraTransform != null)
        {
            Vector3 forward = cameraTransform.forward;
            Vector3 right = cameraTransform.right;
            forward.y = 0;
            right.y = 0;
            forward.Normalize();
            right.Normalize();
            move = forward * moveInput.y + right * moveInput.x;
        }
        else
        {
            move = new Vector3(moveInput.x, 0, moveInput.y);
        }

        controller.Move(move * speed * Time.deltaTime);

        velocity.y += gravity * Time.deltaTime;
        controller.Move(velocity * Time.deltaTime);

        if (interactPressed)
        {
            interactPressed = false;
            TryInteract();
        }
    }

    void TryInteract()
    {
        Ray ray = new Ray(transform.position + Vector3.up * 0.5f, transform.forward);
        if (Physics.Raycast(ray, out RaycastHit hit, 3f))
        {
            var glimmer = hit.collider.GetComponent<Glimmer>();
            if (glimmer != null)
            {
                glimmer.UseField(hit.point);
                glimmer.UseHearth();
            }

            var altar = hit.collider.GetComponent<ManifestationAltar>();
            if (altar != null)
                altar.AttemptManifest();
        }
    }
}
