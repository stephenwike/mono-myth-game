using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Three-quarter controller. Prefers the InputSystem_Actions asset,
/// falls back to raw Keyboard so WASD always works for the starter.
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
    private bool usingRawKeyboard;

    void Awake()
    {
        controller = GetComponent<CharacterController>();
        if (cameraTransform == null && Camera.main != null)
            cameraTransform = Camera.main.transform;

        // Try to find the project's InputSystem_Actions asset
        InputActionAsset asset = null;
        var all = Resources.FindObjectsOfTypeAll<InputActionAsset>();
        foreach (var a in all)
        {
            if (a != null && a.name.Contains("InputSystem_Actions"))
            {
                asset = a;
                break;
            }
        }
        if (asset == null && all.Length > 0)
            asset = all[0];

        if (asset != null)
        {
            try
            {
                var map = asset.FindActionMap("Player", false);
                if (map != null)
                {
                    moveAction = map.FindAction("Move", false);
                    interactAction = map.FindAction("Interact", false);
                    if (moveAction != null)
                    {
                        moveAction.Enable();
                        interactAction?.Enable();
                        Debug.Log($"Input ready via asset '{asset.name}'. Move action enabled.");
                        return;
                    }
                }
            }
            catch (System.Exception e)
            {
                Debug.LogWarning("Failed to bind actions asset: " + e.Message);
            }
        }

        // Fallback: raw keyboard
        usingRawKeyboard = true;
        Debug.Log("No usable InputActionAsset found — falling back to raw Keyboard (WASD/arrows + E).");
    }

    void Update()
    {
        if (controller.isGrounded && velocity.y < 0)
            velocity.y = -2f;

        Vector2 moveInput = Vector2.zero;
        bool interact = false;

        if (!usingRawKeyboard && moveAction != null)
        {
            moveInput = moveAction.ReadValue<Vector2>();
            interact = interactAction != null && interactAction.WasPressedThisFrame();
        }
        else if (Keyboard.current != null)
        {
            var kb = Keyboard.current;
            if (kb.wKey.isPressed || kb.upArrowKey.isPressed) moveInput.y += 1;
            if (kb.sKey.isPressed || kb.downArrowKey.isPressed) moveInput.y -= 1;
            if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) moveInput.x -= 1;
            if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) moveInput.x += 1;
            interact = kb.eKey.wasPressedThisFrame;
        }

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

        if (move.sqrMagnitude > 0.01f)
            controller.Move(move.normalized * speed * Time.deltaTime);

        velocity.y += gravity * Time.deltaTime;
        controller.Move(velocity * Time.deltaTime);

        if (interact)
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
