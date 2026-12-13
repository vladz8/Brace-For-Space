using UnityEngine;
using UnityEngine.InputSystem; // like a Python import, gives access to InputAction and InputSystem

// Goes on the Ship. Step 6, direct movement: WASD is the direction you want to go, and the ship gets there almost instantly.
// The old physics flight (thrust and turn, gravity, orbits, boost, fuel) is retired. It's saved in the commit before this change
public class ShipMovement : MonoBehaviour
{
    // 6.3 Speed
    public float topSpeed = 8f; // top speed with no cargo, in units/s
    public float acceleration = 150f; // how fast the velocity changes towards what you're pressing, in units/s². 8 / 150 ≈ 0.05 s to reach full speed, and the same to stop

    // 6.5 Cargo
    public float cargoMass = 20f; // the package you're carrying, in kg. Heavier = lower top speed. Later the contract will set this
    public float maxCargoMass = 100f; // the heaviest cargo in the game. At this weight the ship is at its slowest
    public float cargoSlowdown = 0.25f; // how much a full load cuts the top speed: 0.25 = 25% slower

    // 6.6 Tilt, only visual
    public Transform model; // the "Model" child that holds the ship's shapes, drag it in here in the Inspector. Only this leans, the Ship itself never rotates
    public float maxTilt = 20f; // how far the model leans at full sideways speed, in degrees
    public float tiltSpeed = 150f; // how fast the lean can change, in degrees per second, so it eases in and out instead of snapping

    InputAction moveAction; // handle to the "Move" action (WASD, arrow keys, gamepad stick), found once in Start

    Vector2 moveInput; // what the player is pressing, clamped to length 1: x = left/right, y = forward/back. A field (not a local variable) so the readout can show it
    Vector2 velocity; // current velocity in units/s, same flat-plane layout as before: x = world x, y = world z
    float currentTopSpeed; // top speed after the cargo slowdown, worked out every frame
    float tilt; // the model's current lean in degrees

    // Called once by Unity before the first Update
    void Start()
    {
        moveAction = InputSystem.actions.FindAction("Move"); // look up the "Move" action once and keep it, like self.move_action = actions["Move"] in Python
    }

    // Called by Unity once per frame. Movement lives here now, not in FixedUpdate: it isn't a physics simulation any more, and moving every frame looks smoother
    void Update()
    {
        float dt = Time.deltaTime; // seconds since the last frame, about 0.017 at 60 fps. It changes from frame to frame, unlike FixedUpdate's steady 0.02

        // 6.2 The input is now the direction you WANT to go
        moveInput = moveAction.ReadValue<Vector2>(); // A/D = x, W/S = y, each -1 to 1
        moveInput = Vector2.ClampMagnitude(moveInput, 1f); // W+D gives (1, 1), length 1.41, which would be 41% faster diagonally. This shrinks anything longer than 1 to length 1 and leaves shorter input alone

        // 6.5 How loaded is the ship, from 0 (empty) to 1 (full)? Then lower the top speed by up to cargoSlowdown
        float load = Mathf.Clamp01(cargoMass / maxCargoMass); // Clamp01 keeps it between 0 and 1, like max(0, min(1, x)) in Python
        currentTopSpeed = topSpeed * (1f - cargoSlowdown * load); // empty: 8 * 1 = 8 units/s. Full: 8 * 0.75 = 6 units/s

        // 6.3 The velocity you want, and get there fast but not in zero time
        Vector2 targetVelocity = moveInput * currentTopSpeed; // direction times speed. No keys pressed = (0, 0) = stop
        velocity = Vector2.MoveTowards(velocity, targetVelocity, acceleration * dt); // move velocity towards the target by at most acceleration·dt this frame. It lands exactly on the target, never overshoots

        // 6.4 Move: x += v·dt, the same idea as the physics version, just once per frame now
        transform.position += new Vector3(velocity.x, 0f, velocity.y) * dt; // velocity.y goes into world z, the height stays the same

        // 6.6 Lean the model towards the sideways movement
        float targetTilt = -velocity.x / currentTopSpeed * maxTilt; // full speed right = -20°, full speed left = +20°, straight ahead = 0. Minus because a positive z rotation in Unity lifts the right side
        tilt = Mathf.MoveTowards(tilt, targetTilt, tiltSpeed * dt); // ease the lean towards the target, the same "move towards at a max rate" idea as the velocity
        if (model != null) // only if a Model was dragged into the box, like "if model is not None:" in Python
        {
            model.localRotation = Quaternion.Euler(0f, 0f, tilt); // roll around the forward (z) axis. localRotation is relative to the parent Ship, which never rotates
        }
    }

    // Called by Unity to draw simple on-screen text. Temporary debug readout, replaced by the real HUD in step 16
    void OnGUI()
    {
        GUI.skin.label.fontSize = 20; // default text is tiny, this makes every label below bigger

        // new Rect(x, y, width, height) = where to draw, in pixels from the top-left of the screen. $"..." is C#'s f-string, :F1 = Python's :.1f
        GUI.Label(new Rect(10, 10, 500, 25), $"Speed: {velocity.magnitude:F1} / {currentTopSpeed:F1} units/s"); // current speed / top speed right now
        GUI.Label(new Rect(10, 35, 500, 25), $"Input: x {moveInput.x:F2}, y {moveInput.y:F2}   length {moveInput.magnitude:F2}"); // the length should never go above 1.00, even on diagonals
        GUI.Label(new Rect(10, 60, 500, 25), $"Position: x {transform.position.x:F1}, z {transform.position.z:F1}");
        GUI.Label(new Rect(10, 85, 500, 25), $"Cargo: {cargoMass:F0} / {maxCargoMass:F0} kg"); // F0 = no decimals
        GUI.Label(new Rect(10, 110, 500, 25), $"Tilt: {tilt:F0}°");
    }
}
