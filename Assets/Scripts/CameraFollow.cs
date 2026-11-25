using UnityEngine;

// Goes on the Main Camera: keeps it tilted down at the ship and slides along with it, without ever rotating
public class CameraFollow : MonoBehaviour
{
    public Transform target; // the object to follow, drag Ship onto this box in the Inspector (like passing an object reference in Python)
    public float tiltAngle = 55f; // how far the camera looks down, in degrees (0 = straight ahead, 90 = straight down)
    public float distance = 20f; // how far the camera sits from the ship along its line of sight, bigger = zoomed out

    // Called by Unity every frame AFTER all Update and FixedUpdate calls, so the ship has already moved and the camera never lags a step behind
    void LateUpdate()
    {
        if (target == null) return; // nothing dragged into the target box yet, so do nothing instead of crashing (like "if target is None: return")

        float angle = tiltAngle * Mathf.Deg2Rad; // Sin and Cos need radians, same as in ShipMovement

        // Where the camera sits relative to the ship: up by distance * sin, back (towards -z) by distance * cos.
        // Looking down at tiltAngle from that spot points straight at the ship, so it stays centred on screen.
        Vector3 offset = new Vector3(0f, distance * Mathf.Sin(angle), -distance * Mathf.Cos(angle));

        transform.position = target.position + offset; // follow: same offset from the ship every frame
        transform.rotation = Quaternion.Euler(tiltAngle, 0f, 0f); // tilt down around the x axis only, never turns with the ship so the map stays steady
    }
}
