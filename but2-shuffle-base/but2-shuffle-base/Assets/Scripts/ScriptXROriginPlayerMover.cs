using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using TMPro; 

public class ScriptXROriginPlayerMover : MonoBehaviour
{
    public GameObject xrOrigin;
    public float moveSpeed = 1.0f;    
    public float rotateSpeed = 90.0f; // degrés par seconde
    public TextMeshProUGUI tmp;
    public GameObject racketPlayerPC;

    private Vector2 moveInput;
   private float rotateInput;

   void Start()
    {
        tmp.text = "Game started";
    }

    void Update()
    {
        if (xrOrigin == null)
        {
            Debug.LogError("XROrigin is not assigned.");
            return;
        }

        Vector3 moveDirection = new Vector3(moveInput.x, 0, moveInput.y);
        Vector3 move = moveDirection * moveSpeed * Time.deltaTime;

        xrOrigin.transform.Translate(move, Space.Self);

         // Rotation sur l'axe Y 
        if (rotateInput != 0)
        {
            float rotationAmount = rotateInput * rotateSpeed * Time.deltaTime;
            xrOrigin.transform.Rotate(Vector3.up, rotationAmount, Space.World);
        }
    }


    public void OnMove(InputValue movementValue)
    {
        Debug.Log("XROrigin OnMove called");
        moveInput = movementValue.Get<Vector2>();

    }

    public void OnRotate(InputValue rotationValue)
    {
        Debug.Log("XROrigin OnRotate called");
        rotateInput = rotationValue.Get<float>();
    }

}
