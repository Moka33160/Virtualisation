using UnityEngine;
using UnityEngine.InputSystem;

public class MoveByMouseScript : MonoBehaviour
{
    [SerializeField]
    private Camera mainCamera;

    private InputAction moveAction;
    private InputAction clickAction;

    private void Awake()
    {
        // Action pour la position de la souris
        moveAction = new InputAction(type: InputActionType.Value, binding: "<Mouse>/position", expectedControlType: "Vector2");
        // Action pour le clic gauche
        clickAction = new InputAction(type: InputActionType.Button, binding: "<Mouse>/leftButton");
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
        // Si le clic gauche est enfoncé
        if (clickAction.IsPressed())
        {
            Vector2 mouseScreenPosition = moveAction.ReadValue<Vector2>();
            Vector3 worldPosition = GetWorldPosition(mouseScreenPosition);
            Vector3 newPosition = new Vector3(worldPosition.x, transform.position.y, worldPosition.y);
            transform.position = newPosition;
            // garder la raquette près du bord de la table
            if (transform.position.z > -4)
                transform.position = new Vector3(transform.position.x, transform.position.y, -4);
        }
    }

    private Vector3 GetWorldPosition(Vector2 screenPosition)
    {
        // On place la position Z à une distance fixe pour éviter les problèmes de profondeur
        Vector3 mouseWorldPos = mainCamera.ScreenToWorldPoint(
            new Vector3(screenPosition.x, screenPosition.y, mainCamera.nearClipPlane + 10f)
        );
        mouseWorldPos = new Vector3( mouseWorldPos.x / 4 , -4 +  (mouseWorldPos.y/4) , mouseWorldPos.z);
        return mouseWorldPos;
    }
}