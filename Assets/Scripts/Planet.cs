using UnityEngine;

// Goes on a planet (a Sphere). Since step 6 the ship ignores gravity, so for now a planet is just scenery.
// GM comes back for the black-hole stretch goal, and a planet becomes the delivery destination in step 13
public class Planet : MonoBehaviour
{
    public float GM = 2000f; // gravity strength: G (gravitational constant) times the planet's mass M, combined into one number because only the product ever matters
    public float radius = 5f; // size of the planet, in units. Awake scales the sphere to match

    // Called by Unity once, before any Start. Makes the sphere's size match the radius, so what you see is what the code uses
    void Awake()
    {
        transform.localScale = Vector3.one * radius * 2f; // Unity's sphere is 1 unit across (radius 0.5), so scale = diameter = radius * 2
    }

    // Position on the flat play plane: x = world x, y = world z
    public Vector2 Position2D => new Vector2(transform.position.x, transform.position.z); // "=>" makes a read-only property, like Python's @property
}
