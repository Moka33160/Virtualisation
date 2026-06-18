using UnityEngine;

public class CollisionScript : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    [SerializeField] float speed = 8f;
    void OnCollisionEnter(Collision collision){
        // Vitesse relative au moment du choc 
        Vector3 vel = collision.relativeVelocity;
        Rigidbody rb = GetComponent<Rigidbody>();
        Debug.Log(vel.ToString());
        // always forward action
        if (vel.z < 0)
        {
            vel = new Vector3( vel.x, vel.y, -vel.z);
        }
        rb.linearVelocity = vel.normalized * speed;
    }
}
