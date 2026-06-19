using UnityEngine;

public class CollisionScript : MonoBehaviour
{
    [SerializeField] float speed = 8f;

    void OnCollisionEnter(Collision collision)
    {
        Rigidbody rb = GetComponent<Rigidbody>();
        if (rb == null || collision.contactCount == 0)
            return;

        Vector3 velocity = rb.linearVelocity;
        if (velocity.sqrMagnitude < 0.01f)
            velocity = collision.relativeVelocity;

        Vector3 normal = collision.GetContact(0).normal;
        Vector3 reflectedVelocity = Vector3.Reflect(velocity, normal);
        reflectedVelocity.y = 0f;

        string otherName = collision.gameObject.name.ToLowerInvariant();
        if (otherName.Contains("raquette") || otherName.Contains("paddle"))
        {
            float directionAwayFromPaddle = collision.transform.position.z > transform.position.z ? -1f : 1f;
            reflectedVelocity.z = Mathf.Abs(reflectedVelocity.z) * directionAwayFromPaddle;

            if (Mathf.Abs(reflectedVelocity.z) < speed * 0.55f)
                reflectedVelocity.z = speed * 0.55f * directionAwayFromPaddle;
        }

        if (Mathf.Abs(reflectedVelocity.z) < 0.25f)
            reflectedVelocity.z = normal.z > 0f ? speed : -speed;

        rb.linearVelocity = reflectedVelocity.normalized * speed;
        ShufflepuckAudioManager.Instance?.PlayCollision(collision);
    }
}
