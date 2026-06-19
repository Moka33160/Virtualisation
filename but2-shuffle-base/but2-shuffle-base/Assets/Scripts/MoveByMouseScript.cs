using UnityEngine;
using UnityEngine.InputSystem;

public class MoveByMouseScript : MonoBehaviour
{
    [SerializeField] private Camera mainCamera;
    [SerializeField] private float minX = -1.35f;
    [SerializeField] private float maxX = 1.35f;
    [SerializeField] private float minZ = -5.2f;
    [SerializeField] private float maxZ = -4f;
    [SerializeField] private float maxMoveSpeed = 14f;

    private InputAction moveAction;
    private InputAction clickAction;
    private Rigidbody paddleBody;
    private Vector3 targetPosition;
    private bool hasTargetPosition;

    private void Awake()
    {
        moveAction = new InputAction(type: InputActionType.Value, binding: "<Mouse>/position", expectedControlType: "Vector2");
        clickAction = new InputAction(type: InputActionType.Button, binding: "<Mouse>/leftButton");

        if (mainCamera == null)
            mainCamera = Camera.main;

        paddleBody = GetComponent<Rigidbody>();
        if (paddleBody != null)
        {
            paddleBody.useGravity = false;
            paddleBody.isKinematic = true;
            paddleBody.interpolation = RigidbodyInterpolation.Interpolate;
            paddleBody.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
        }

        targetPosition = transform.position;
        hasTargetPosition = true;
    }

    private void OnEnable()
    {
        moveAction.Enable();
        clickAction.Enable();
    }

    private void OnDisable()
    {
        moveAction.Disable();
        clickAction.Disable();
    }

    private void Update()
    {
        if (!clickAction.IsPressed())
            return;

        Vector2 mouseScreenPosition = moveAction.ReadValue<Vector2>();
        Vector3 worldPosition = GetWorldPosition(mouseScreenPosition);
        targetPosition = new Vector3(
            Mathf.Clamp(worldPosition.x, minX, maxX),
            transform.position.y,
            Mathf.Clamp(worldPosition.y, minZ, maxZ)
        );
        hasTargetPosition = true;
    }

    private void FixedUpdate()
    {
        if (!hasTargetPosition)
            return;

        Vector3 nextPosition = Vector3.MoveTowards(transform.position, targetPosition, maxMoveSpeed * Time.fixedDeltaTime);
        if (paddleBody != null)
            paddleBody.MovePosition(nextPosition);
        else
            transform.position = nextPosition;
    }

    private Vector3 GetWorldPosition(Vector2 screenPosition)
    {
        if (mainCamera == null)
            return transform.position;

        Vector3 mouseWorldPos = mainCamera.ScreenToWorldPoint(
            new Vector3(screenPosition.x, screenPosition.y, mainCamera.nearClipPlane + 10f)
        );

        return new Vector3(mouseWorldPos.x / 4f, -4f + mouseWorldPos.y / 4f, mouseWorldPos.z);
    }
}
