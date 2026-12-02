using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Three-quarter controller that polls the new Input System directly.
/// Works even if PlayerInput callbacks aren't wired.
/// </summary>
[RequireComponent(typeof(CharacterController))]
public class SimpleIslandController : MonoBehaviour
{
    public float speed = 5f;
    public float gravity = -9.81f;
    public Transform cameraTransform;

    private CharacterController controller;
    private Vector3 velocity;
    private InputAction moveAction;
    private InputAction interactAction;

    void Awake()
    {
        controller = GetComponent<CharacterController>();
        if (cameraTransform == null && Camera.main != null)
            cameraTransform = Camera.main.transform;

        // Find the actions asset that Unity created
        var asset = Object.FindAnyObjectByType<PlayerInput>()?.actions;
        if (asset == null)
        {
            var all = Resources.FindObjectsOfTypeAll<InputActionAsset>();
            if (all.Length > 0) asset = all[0];
        }

        if (asset != null)
        {
            var map = asset.FindActionMap("Player", true);
            moveAction = map.FindAction("Move", true);
            interactAction = map.FindAction("Interact", true);
            moveAction.Enable();
            interactAction.Enable();
        }
        else
        {
            Debug.LogWarning("No InputActionAsset found. WASD will not work until one is assigned.");
        }
    }

    void Update()
    {
        if (controller.isGrounded && velocity.y < 0)
            velocity.y = -2f;

        Vector2 moveInput = moveAction != null ? moveAction.ReadValue<Vector2>() : Vector2.zero;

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

        if (interactAction != null && interactAction.WasPressedThisFrame())
            TryInteract();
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

    void OnDestroy()
    {
        moveAction?.Disable();
        interactAction?.Disable();
    }
}
