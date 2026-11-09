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

    // Update is called once per frame
    void Update()
    {
        
    }
}
