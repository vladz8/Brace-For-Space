using UnityEngine;
using UnityEngine.InputSystem; // like a Python import, gives access to InputAction and InputSystem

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
    public float thrustForce = 500f; // engine force in newtons, a = F / m = 500 / 100 = 5 units/s² while W is held
    public float turnSpeed = 6f; // how fast A/D turns the ship, in radians per second (6 is about 344 degrees a second, almost a full turn), fast so the nose snaps round

    public float dodgeForce = 5000f; // side thruster force in newtons, a = 5000 / 100 = 50 units/s², 10x the main engine
    public float dodgeDuration = 0.15f; // how long one dodge burst fires, in seconds, so one dodge adds 50 * 0.15 = 7.5 units/s sideways
    public float dodgeCooldown = 0.6f; // seconds before you can dodge again, so you can't spam it

    InputAction moveAction; // handle to the "Move" action from the Input System (WASD, arrow keys, gamepad stick), found once in Start

    int dodgeRequest; // set in Update when Q (-1, left) or E (+1, right) is pressed, used up in the next FixedUpdate, 0 = no request
    int dodgeDirection; // which way the current burst pushes: -1 = left, +1 = right
    float dodgeTimeLeft; // seconds of side thrust left in the current burst, 0 = not dodging
    float dodgeCooldownLeft; // seconds until the next dodge is allowed, 0 or less = ready

    ShipState state; // defining variable state as a data type ShipState
    
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        state.position = new Vector2(transform.position.x, transform.position.z); // Initialize the position of the ship to the current position of the GameObject in 2D space
        state.velocity = Vector2.zero; // Initialize the velocity of the ship to zero
        state.heading = transform.eulerAngles.y * Mathf.Deg2Rad; // Initialize the heading of the ship to the current rotation of the GameObject in radians
        state.mass = startMass; // Initialize the mass of the ship to the starting mass

        moveAction = InputSystem.actions.FindAction("Move"); // look up the "Move" action once and keep it, like self.move_action = actions["Move"] in Python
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
        float dt = Time.fixedDeltaTime; // length of one physics step, 0.02 s, saved in a short name because it's used more than once

        Vector2 move = moveAction.ReadValue<Vector2>(); // read the keys: move.x = A/D (-1 to 1), move.y = W/S (-1 to 1), <Vector2> says what type we expect back

        state.heading += move.x * turnSpeed * dt; // turning: D (+1) increases the heading = turns clockwise seen from above = right, A (-1) turns left

        Vector2 forward = new Vector2(Mathf.Sin(state.heading), Mathf.Cos(state.heading)); // direction the nose points, length 1: heading 0 gives (0, 1) = world +z, heading 90° gives (1, 0) = world +x
        Vector2 force = forward * move.y * thrustForce; // W pushes along the nose, S pushes backwards, nothing pressed = zero force (ship drifts)

        // Dodge: start a new burst if Q/E was pressed and the cooldown is over
        if (dodgeRequest != 0 && dodgeCooldownLeft <= 0f)
        {
            dodgeDirection = dodgeRequest; // remember which way this burst pushes
            dodgeTimeLeft = dodgeDuration; // fire the side thruster for the next 0.15 s
            dodgeCooldownLeft = dodgeCooldown; // and block the next dodge for 0.6 s
        }
        dodgeRequest = 0; // request used up (a press during the cooldown is simply ignored)

        // While a burst is firing, add a strong push to the ship's right (+1) or left (-1). It's a real force, so it goes through Step like the engine and orbits still work
        if (dodgeTimeLeft > 0f)
        {
            Vector2 right = new Vector2(Mathf.Cos(state.heading), -Mathf.Sin(state.heading)); // the nose direction turned 90° clockwise: heading 0 gives (1, 0) = world +x = right on screen
            force += right * dodgeDirection * dodgeForce; // add to the engine force, both act at the same time
            dodgeTimeLeft -= dt; // count the burst down
        }
        dodgeCooldownLeft -= dt; // count the cooldown down every step

        state = Step(state, force, dt); // run physics with the engine force and SAVE the result
        transform.position = new Vector3(state.position.x, transform.position.y, state.position.y); // copy physics position onto the cube, state .y goes into world z, height stays the same
        transform.rotation = Quaternion.Euler(0f, state.heading * Mathf.Rad2Deg, 0f); // turn the cube to face the heading, converted from radians back to degrees, only around the up (y) axis
    }

    // Called by Unity once per frame. Key PRESSES are read here, not in FixedUpdate: a quick tap can start and end between two physics steps and be missed there
    void Update()
    {
        if (Keyboard.current == null) return; // no keyboard plugged in, nothing to read (like "if keyboard is None: return")

        if (Keyboard.current.qKey.wasPressedThisFrame) dodgeRequest = -1; // Q = dodge left. wasPressedThisFrame is true only on the frame the key goes down, so holding it doesn't repeat
        if (Keyboard.current.eKey.wasPressedThisFrame) dodgeRequest = 1; // E = dodge right
    }

    // Called by Unity to draw simple on-screen text, name must be spelled exactly like this. Temporary debug readout, replaced by the real HUD in step 11
    void OnGUI()
    {
        GUI.skin.label.fontSize = 20; // default text is tiny, this makes every label below bigger

        float speed = state.velocity.magnitude; // speed = length of the velocity arrow, like math.hypot(v.x, v.y) in Python
        float headingDegrees = Mathf.Repeat(state.heading * Mathf.Rad2Deg, 360f); // heading in degrees, wrapped into 0-360 like % 360 in Python, because turning keeps adding to it forever

        // new Rect(x, y, width, height) = where to draw, in pixels from the TOP-LEFT of the screen. Each label is 25 pixels lower than the last
        // $"..." is C#'s f-string, {speed:F1} = Python's {speed:.1f} = one decimal place
        GUI.Label(new Rect(10, 10, 400, 25), $"Speed: {speed:F1} units/s");
        GUI.Label(new Rect(10, 35, 400, 25), $"Position: x {state.position.x:F1}, z {state.position.y:F1}"); // state.position.y is world z, so it's labelled z
        GUI.Label(new Rect(10, 60, 400, 25), $"Heading: {headingDegrees:F0}°"); // F0 = no decimals
        GUI.Label(new Rect(10, 85, 400, 25), dodgeCooldownLeft <= 0f ? "Dodge: READY" : $"Dodge: {dodgeCooldownLeft:F1} s"); // condition ? a : b is Python's "a if condition else b"
    }
}
