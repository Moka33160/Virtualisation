using UnityEngine;

public class ShufflepuckAIController : MonoBehaviour
{
    private Transform puck;
    private Rigidbody puckBody;
    private ShufflepuckGameManager.Difficulty difficulty;
    private float speed;
    private float reactionDelay;
    private float precision;
    private float homeZ;
    private float minX;
    private float maxX;
    private float minZ;
    private float maxZ;
    private float reactionTimer;
    private float trackedPuckX;

    public void Configure(Transform puckTransform, ShufflepuckGameManager.Difficulty selectedDifficulty, float tableHalfWidth, float aiZ)
    {
        puck = puckTransform;
        puckBody = puck != null ? puck.GetComponent<Rigidbody>() : null;
        difficulty = selectedDifficulty;
        homeZ = aiZ;
        minX = -tableHalfWidth;
        maxX = tableHalfWidth;
        minZ = 3.85f;
        maxZ = 5.1f;

        switch (difficulty)
        {
            case ShufflepuckGameManager.Difficulty.Facile:
                speed = 2.2f;
                reactionDelay = 0.28f;
                precision = 0.55f;
                break;
            case ShufflepuckGameManager.Difficulty.Moyen:
                speed = 4.0f;
                reactionDelay = 0.12f;
                precision = 0.25f;
                break;
            default:
                speed = 6.5f;
                reactionDelay = 0.03f;
                precision = 0.08f;
                break;
        }
    }

    private void Update()
    {
        if (puck == null)
            return;

        reactionTimer -= Time.deltaTime;
        if (reactionTimer <= 0f)
        {
            trackedPuckX = GetTargetX();
            reactionTimer = reactionDelay;
        }

        float targetX = Mathf.Clamp(trackedPuckX, minX, maxX);
        float targetZ = GetTargetZ();
        Vector3 targetPosition = new Vector3(targetX, transform.position.y, targetZ);
        transform.position = Vector3.MoveTowards(transform.position, targetPosition, speed * Time.deltaTime);
    }

    private float GetTargetX()
    {
        float target = puck.position.x;

        if (difficulty != ShufflepuckGameManager.Difficulty.Facile && puckBody != null && Mathf.Abs(puckBody.linearVelocity.z) > 0.05f)
        {
            float travelTime = Mathf.Abs((homeZ - puck.position.z) / puckBody.linearVelocity.z);
            target += puckBody.linearVelocity.x * Mathf.Clamp(travelTime, 0f, 0.8f);
        }

        return target + Random.Range(-precision, precision);
    }

    private float GetTargetZ()
    {
        return homeZ;
    }
}
