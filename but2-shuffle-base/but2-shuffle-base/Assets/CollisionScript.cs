using UnityEngine;

public class CollisionScript : MonoBehaviour
{
    [SerializeField] private float baseSpeed = 8f;
    [SerializeField] private float maxSpeed = 13f;
    [SerializeField] private float hitAcceleration = 0.35f;
    [SerializeField] private float paddleBounceBoost = 1.12f;

    private float currentSpeed;

    private void Awake()
    {
        currentSpeed = baseSpeed;
    }

    public void ConfigurePhysics(float newBaseSpeed, float newMaxSpeed, float newHitAcceleration, float newPaddleBounceBoost)
    {
        baseSpeed = newBaseSpeed;
        maxSpeed = Mathf.Max(newBaseSpeed, newMaxSpeed);
        hitAcceleration = newHitAcceleration;
        paddleBounceBoost = newPaddleBounceBoost;
        ResetSpeed();
    }

    public void ResetSpeed()
    {
        currentSpeed = baseSpeed;
    }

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
        bool hitPaddle = otherName.Contains("raquette") || otherName.Contains("paddle");
        if (hitPaddle)
        {
            float directionAwayFromPaddle = collision.collider.transform.position.z > transform.position.z ? -1f : 1f;
            float sideOffset = transform.position.x - collision.collider.transform.position.x;

            reflectedVelocity.x += sideOffset * 2.2f;
            reflectedVelocity.z = Mathf.Abs(reflectedVelocity.z) * directionAwayFromPaddle;

            if (Mathf.Abs(reflectedVelocity.z) < currentSpeed * 0.65f)
                reflectedVelocity.z = currentSpeed * 0.65f * directionAwayFromPaddle;
        }

        if (Mathf.Abs(reflectedVelocity.z) < 0.25f)
            reflectedVelocity.z = normal.z > 0f ? currentSpeed : -currentSpeed;

        float acceleration = hitPaddle ? hitAcceleration * 1.35f : hitAcceleration * 0.55f;
        currentSpeed = Mathf.Min(maxSpeed, currentSpeed + acceleration);
        float targetSpeed = hitPaddle ? currentSpeed * paddleBounceBoost : currentSpeed;

        rb.linearVelocity = reflectedVelocity.normalized * Mathf.Min(maxSpeed, targetSpeed);
        ShufflepuckAudioManager.Instance?.PlayCollision(collision);
    }
}
