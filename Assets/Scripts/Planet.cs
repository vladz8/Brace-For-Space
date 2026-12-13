using UnityEngine;

// Goes on a planet (a Sphere). Holds the two numbers gravity needs. The ship finds every Planet in the scene when the game starts
public class Planet : MonoBehaviour
{
    public float GM = 2000f; // gravity strength: G (gravitational constant) times the planet's mass M, combined into one number because only the product ever matters
    public float radius = 5f; // size of the planet's surface, in units. Used for the sphere's size now, and for the crash check in step 9
    public float influenceRadius = 30f; // inside this distance the ship's flight assist switches off and you fly on pure physics (orbits, slingshots)

    // Called by Unity once, before any Start. Makes the sphere's size match the radius, so what you see is what the physics uses
    void Awake()
    {
        transform.localScale = Vector3.one * radius * 2f; // Unity's sphere is 1 unit across (radius 0.5), so scale = diameter = radius * 2
    }

    // Position on the flat play plane, in the same layout as ShipState: x = world x, y = world z
    public Vector2 Position2D => new Vector2(transform.position.x, transform.position.z); // "=>" makes a read-only property, like Python's @property
}
