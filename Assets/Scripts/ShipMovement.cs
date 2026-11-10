using UnityEngine;

public class ShipMovement : MonoBehaviour
{
    public struct ShipState // Struct to hold the state of the ship kind of like a data class in python
    {
        public Vector2 position;    // Position of the ship in 2D space x = world x, y = world z, no y height always zero only x and z left/right forward/back
        public Vector2 velocity;    // Velocity of the ship in 2D space
        public float heading;       // Heading of the ship in radians
        public float mass;          // Mass of the ship
    }
    
    public float startMass = 100f; // variable of the Starting mass of the ship. f makes the number a float
    
    ShipState state; // defining variable state as a data type ShipState
    
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        state.position = new Vector2(transform.position.x, transform.position.z); // Initialize the position of the ship to the current position of the GameObject in 2D space
        state.velocity = Vector2.zero; // Initialize the velocity of the ship to zero
        state.heading = transform.eulerAngles.y * Mathf.Deg2Rad; // Initialize the heading of the ship to the current rotation of the GameObject in radians
        state.mass = startMass; // Initialize the mass of the ship to the starting mass
    }

    // Physics step: takes a copy of the state, moves it forward by deltaTime seconds, and returns the new state (like a Python function that returns a new object)
    ShipState Step(ShipState state, Vector2 force, float deltaTime)
    {
        Vector2 acceleration = force / state.mass; // a = F / m, Vector2 because acceleration has a direction
        state.velocity += acceleration * deltaTime; // v += a * dt, update velocity first (semi-implicit Euler)
        state.position += state.velocity * deltaTime; // x += v * dt, using the NEW velocity
        return state; // hand back the updated copy, the real state only changes if the caller saves it
    }

    // Called by Unity 50 times a second (every 0.02 s), name must be spelled exactly like this
    void FixedUpdate()
    {
        state = Step(state, Vector2.zero, Time.fixedDeltaTime); // run physics and SAVE the result, Vector2.zero = no engine force yet (W key comes in 3.5), Time.fixedDeltaTime = 0.02 s
        transform.position = new Vector3(state.position.x, transform.position.y, state.position.y); // copy physics position onto the cube, state .y goes into world z, height stays the same
        transform.rotation = Quaternion.Euler(0f, state.heading * Mathf.Rad2Deg, 0f); // turn the cube to face the heading, converted from radians back to degrees, only around the up (y) axis
    }

    void Update()
    {
        
    }
}
