using UnityEngine;
using Unity.XR.CoreUtils;

[RequireComponent(typeof(XROrigin))]
[RequireComponent(typeof(CharacterController))]
public class PlayerCollisionGuard : MonoBehaviour
{
    [SerializeField] private Collider floor;
    [SerializeField] private float bodyRadius = 0.22f;
    [SerializeField] private float wallMargin = 0.25f;

    [SerializeField]
    private bool protectSimulatedMovement = true;

    private Camera view;
    private CharacterController controller;

    private Vector3 previousHeadPosition;
    private Vector3 spawnHeadPosition;

    private bool initialized;

    private void Start()
    {
        view = GetComponent<XROrigin>().Camera;
        controller = GetComponent<CharacterController>();

        if (floor == null)
        {
            GameObject floorObject = GameObject.Find("Floor");

            if (floorObject != null)
                floor = floorObject.GetComponent<Collider>();
        }
    }

    private void LateUpdate()
    {
        if (view == null || floor == null)
            return;

        Vector3 head = view.transform.position;
        Bounds bounds = floor.bounds;

        if (!initialized)
        {
            spawnHeadPosition = head;

            spawnHeadPosition.y = Mathf.Max(
                head.y,
                bounds.max.y + 1.35f
            );

            previousHeadPosition = head;
            initialized = true;
        }

        // Return the player if they fall below the scene.
        if (head.y < bounds.max.y - 0.15f ||
            transform.position.y < bounds.max.y - 0.75f)
        {
            MoveRig(spawnHeadPosition - head);

            previousHeadPosition = view.transform.position;

            Debug.Log("Player returned to safe position");
            return;
        }

        if (Application.isEditor && protectSimulatedMovement)
        {
            Vector3 movement = head - previousHeadPosition;
            movement.y = 0f;

            Vector3 safePosition = ResolveMovement(
                previousHeadPosition,
                movement,
                bounds.max.y
            );

            Vector3 target = head;

            target.x = Mathf.Clamp(
                safePosition.x,
                bounds.min.x + wallMargin,
                bounds.max.x - wallMargin
            );

            target.z = Mathf.Clamp(
                safePosition.z,
                bounds.min.z + wallMargin,
                bounds.max.z - wallMargin
            );

            Vector3 correction = target - head;

            if (correction.sqrMagnitude > 0.000001f)
                MoveRig(correction);
        }

        previousHeadPosition = view.transform.position;
    }

    private Vector3 ResolveMovement(
        Vector3 start,
        Vector3 movement,
        float floorHeight)
    {
        Vector3 position = start;
        Vector3 remaining = movement;

        const float skin = 0.02f;

        // Multiple passes allow sliding along walls and corners.
        for (int iteration = 0; iteration < 3; iteration++)
        {
            float distance = remaining.magnitude;

            if (distance < 0.0001f)
                break;

            Vector3 direction = remaining.normalized;

            Vector3 bottom = new Vector3(
                position.x,
                floorHeight + bodyRadius + 0.05f,
                position.z
            );

            Vector3 top = new Vector3(
                position.x,
                Mathf.Max(bottom.y, position.y),
                position.z
            );

            RaycastHit[] hits = Physics.CapsuleCastAll(
                bottom,
                top,
                bodyRadius,
                direction,
                distance + skin,
                ~0,
                QueryTriggerInteraction.Ignore
            );

            float closestDistance = float.MaxValue;
            Vector3 wallNormal = Vector3.zero;

            foreach (RaycastHit hit in hits)
            {
                if (hit.distance <= 0.001f)
                    continue;

                if (hit.collider == floor)
                    continue;

                if (hit.collider.transform.IsChildOf(transform))
                    continue;

                if (hit.collider.attachedRigidbody != null)
                    continue;

                Vector3 normal = hit.normal;
                normal.y = 0f;

                if (normal.sqrMagnitude < 0.0001f)
                    continue;

                normal.Normalize();

                // Ignore surfaces we are moving parallel to
                // or moving away from.
                if (Vector3.Dot(direction, normal) >= -0.001f)
                    continue;

                if (hit.distance < closestDistance)
                {
                    closestDistance = hit.distance;
                    wallNormal = normal;
                }
            }

            // No obstacle: move freely.
            if (closestDistance == float.MaxValue)
            {
                position += remaining;
                break;
            }

            // Move up to the obstacle.
            float allowedDistance = Mathf.Clamp(
                closestDistance - skin,
                0f,
                distance
            );

            Vector3 allowedMovement =
                direction * allowedDistance;

            position += allowedMovement;
            remaining -= allowedMovement;

            // Remove movement toward the wall,
            // keeping movement along its surface.
            remaining = Vector3.ProjectOnPlane(
                remaining,
                wallNormal
            );

            remaining.y = 0f;
        }

        return position;
    }

    private void MoveRig(Vector3 offset)
    {
        bool wasEnabled = controller.enabled;

        controller.enabled = false;

        transform.position += offset;

        controller.enabled = wasEnabled;

        Physics.SyncTransforms();
    }
}