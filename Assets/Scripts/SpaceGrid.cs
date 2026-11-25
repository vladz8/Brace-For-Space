using UnityEngine;

// Draws a big flat grid of thin lines under the play area when the game starts, so you can SEE the ship moving, drifting and dodging.
// Grey-shapes stand-in: the stars in step 10 do the same job later (or keep it, a green vector grid suits the CRT look)
public class SpaceGrid : MonoBehaviour
{
    public float spacing = 10f; // distance between neighbouring lines, in units
    public int halfLines = 25; // lines on each side of the centre, so 25 gives 51 lines each way and a grid 500 x 500 units
    public float height = -1f; // world y of the grid, a little below the ship (y = 0) so it reads as a floor
    public float lineWidth = 0.15f; // thickness of each line
    public Color color = new Color(0.2f, 0.9f, 0.4f, 0.35f); // dim, see-through green (red, green, blue, alpha from 0 to 1)

    void Start()
    {
        Material lineMaterial = new Material(Shader.Find("Sprites/Default")); // a simple flat-colour material that ignores lighting, shared by every line

        float size = halfLines * spacing; // how far the grid reaches from the centre, 250 units by default

        for (int i = -halfLines; i <= halfLines; i++) // like "for i in range(-half_lines, half_lines + 1)" in Python
        {
            float p = i * spacing; // this line's offset from the centre: -250, -240, ... 240, 250

            MakeLine(new Vector3(p, height, -size), new Vector3(p, height, size), lineMaterial); // a line running along z, at x = p
            MakeLine(new Vector3(-size, height, p), new Vector3(size, height, p), lineMaterial); // a line running along x, at z = p
        }
    }

    // Creates one child object holding a LineRenderer that draws a straight line from a to b
    void MakeLine(Vector3 a, Vector3 b, Material lineMaterial)
    {
        GameObject line = new GameObject("GridLine"); // a new empty object, like creating one in the Hierarchy by hand
        line.transform.SetParent(transform, false); // put it under the Grid object, so the Hierarchy stays tidy

        LineRenderer lr = line.AddComponent<LineRenderer>(); // same as clicking Add Component -> Line Renderer
        lr.useWorldSpace = true; // a and b are world positions
        lr.positionCount = 2; // a straight line only needs its two ends
        lr.SetPosition(0, a);
        lr.SetPosition(1, b);
        lr.startWidth = lineWidth;
        lr.endWidth = lineWidth;
        lr.material = lineMaterial;
        lr.startColor = color;
        lr.endColor = color;
        lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; // lines don't need shadows
    }
}
