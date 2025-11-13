using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    // The transform the camera should follow (usually the player).
    public Transform target;

    // Interpolation factor for smoothing the camera movement.
    // Values closer to 0 -> slower / smoother; closer to 1 -> snappier movement.
    public float smoothSpeed = 0.15f;

    // Offset from the target. The Z value is set to -10 in Start() to ensure the camera stays behind the scene.
    public Vector3 offset = new Vector3(0, 0, -10);

    // World-space bounds that the camera center is allowed to move inside.
    private float minX, maxX, minY, maxY;
    private bool hasBounds = false; // True if bounds were successfully calculated.

    void Start()
    {
        // Ensure the offset always keeps the camera at the intended Z distance.
        // This prevents accidental edits in the inspector from putting the camera into the world plane.
        offset.z = -10f;

        // Get the main scene camera. If none exists, abort setup.
        Camera cam = Camera.main;
        if (cam == null) return;

        // Find a GameObject tagged "Background" that defines the playable area's size.
        GameObject background = GameObject.FindGameObjectWithTag("Background");
        if (background == null)
        {
            Debug.LogWarning("No GameObject found with tag 'Background'!");
            return;
        }

        // Try to determine bounds from either a SpriteRenderer or a Collider2D.
        Bounds bounds;
        SpriteRenderer sr = background.GetComponent<SpriteRenderer>();
        if (sr != null)
            bounds = sr.bounds; // Use sprite bounds if present.
        else if (background.GetComponent<Collider2D>() != null)
            bounds = background.GetComponent<Collider2D>().bounds; // Fallback to collider bounds.
        else
        {
            // If neither is present, we can't calculate the camera limits.
            Debug.LogWarning("Background needs a SpriteRenderer or a Collider2D!");
            return;
        }

        // For an orthographic camera:
        // orthographicSize is the half-height of the camera view (in world units).
        // cam.aspect is width / height, so horizontal half-extent = vertical half-extent * aspect.
        float camVertExtent = cam.orthographicSize;
        float camHorzExtent = camVertExtent * cam.aspect;

        // Calculate the min/max positions for the camera's center such that the camera view does not show outside the background bounds.
        // We add/subtract the camera half-extents so the camera's edges stay inside the background.
        minX = bounds.min.x + camHorzExtent;
        maxX = bounds.max.x - camHorzExtent;
        minY = bounds.min.y + camVertExtent;
        maxY = bounds.max.y - camVertExtent;

        // We were able to compute bounds successfully.
        hasBounds = true;
    }

    void LateUpdate()
    {
        // If no target is assigned or bounds weren't set up, do nothing.
        // LateUpdate is used so the camera follows after the target has moved in Update().
        if (!target || !hasBounds) return;

        // Compute the desired camera center position:
        // - Clamp the target's x/y inside the calculated min/max so the camera stays within bounds.
        // - Use offset.z to ensure camera keeps the correct depth (Z position).
        Vector3 desiredPosition = new Vector3(
            Mathf.Clamp(target.position.x, minX, maxX),
            Mathf.Clamp(target.position.y, minY, maxY),
            offset.z // important: keep z fixed to avoid putting the camera inside the scene
        );

        // Smoothly interpolate the camera's current position toward the desired position.
        transform.position = Vector3.Lerp(transform.position, desiredPosition, smoothSpeed);
    }
}
