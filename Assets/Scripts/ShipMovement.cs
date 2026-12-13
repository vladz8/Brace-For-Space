using UnityEngine;
using UnityEngine.InputSystem; // like a Python import, gives access to InputAction and InputSystem

public class ShipMovement : MonoBehaviour
{
    public struct ShipState // Struct to hold the state of the ship kind of like a data class in python
    {
        public Vector2 position;    // Position of the ship in 2D space x = world x, y = world z, no y height always zero only x and z left/right forward/back
        public Vector2 velocity;    // Velocity of the ship in 2D space
        public float heading;       // Heading of the ship in radians
        public float mass;          // TOTAL mass of the ship = dry + cargo + fuel, recalculated every step as fuel burns
        public float fuel;          // fuel left in the tank, in kg
    }

    // One source of gravity, as plain numbers only (no Unity objects), so Step stays reusable for the trajectory line in step 7
    public struct GravityBody
    {
        public Vector2 position; // centre of the planet, same x/z layout as ShipState
        public float gm; // its gravity strength, copied from Planet.GM
        public float influenceRadius; // inside this distance flight assist is off (real physics only), copied from Planet.influenceRadius
    }

    public bool startInOrbit = true; // tick to start the ship in a perfect circular orbit (the step 4.5 test, and later step 9's start), untick to start where the Ship is placed
    public Planet orbitPlanet; // which planet to start orbiting, drag a planet in here in the Inspector
    public float orbitRadius = 20f; // distance from the planet's centre to start at, in units

    GravityBody[] bodies; // every planet in the scene as plain numbers, filled in once in Start (an array is like a fixed-length Python list)

    // Step 5: mass is split into three parts. Only fuel changes during flight, cargo will be set by the contract later
    public float dryMass = 60f; // the empty ship: hull, engines, everything except cargo and fuel, in kg
    public float cargoMass = 20f; // the package you're delivering, in kg. Heavy cargo = sluggish ship
    public float startFuel = 60f; // fuel in the tank at the start, in kg, so a full ship weighs 60 + 20 + 60 = 140 kg
    public float exhaustSpeed = 500f; // how fast the engine throws fuel out the back, in units/s. Fuel burned per second = force / exhaustSpeed, so the 500 N main engine burns 1 kg/s
    public float thrustForce = 500f; // engine force in newtons, a = F / m = 500 / 140 ≈ 3.6 units/s² on a full ship, more as fuel burns
    public float turnSpeed = 6f; // how fast A/D turns the ship, in radians per second (6 is about 344 degrees a second, almost a full turn), fast so the nose snaps round

    public float dodgeForce = 5000f; // side thruster force in newtons, 10x the main engine
    public float dodgeDuration = 0.15f; // how long one dodge burst fires, in seconds, so one dodge adds 50 * 0.15 = 7.5 units/s sideways
    public float dodgeCooldown = 0.6f; // seconds before you can dodge again, so you can't spam it

    // Boost (Shift) and brake (Space): REAL forces that go through Step, so they work everywhere, even in orbit
    public float boostForce = 1500f; // extra forward force while Shift is held, 3x the main engine
    public float boostDrain = 0.5f; // how much of the boost meter is used per second (meter goes 0 to 1, so a full meter lasts 1 / 0.5 = 2 s)
    public float boostRecharge = 0.25f; // how much the meter refills per second while Shift is NOT held (empty to full in 4 s)
    public float brakeForce = 2000f; // force against your direction of travel while Space is held, a = 20 units/s², so 20 units/s stops in 1 s

    // Flight assist: arcade handling, applied AFTER the physics step and only in open space (it fades out near planets so orbits stay real)
    public bool flightAssist = true; // untick for pure physics everywhere (useful for testing and the step 6 validation)
    public float grip = 12f; // how fast your travel direction swings round to follow the nose, in radians per second. High = train tracks, low = drifty ice
    public float coastDrag = 1.2f; // how fast you slow down when W isn't held: each second the speed is multiplied by e^-1.2 ≈ 0.3
    public float maxSpeed = 20f; // normal top speed in open space, units/s
    public float boostMaxSpeed = 35f; // top speed while boosting
    public float overSpeedSlowdown = 15f; // how fast extra speed above the cap is taken away, units/s², so ending a boost eases down instead of snapping
    public float dodgeSlideTime = 0.25f; // grip is paused this long after a dodge starts, otherwise it would instantly cancel the sideways kick
    public float assistFadeWidth = 10f; // assist fades in over this many units outside a planet's influenceRadius, so there's no sudden jolt at the edge

    InputAction moveAction; // handle to the "Move" action from the Input System (WASD, arrow keys, gamepad stick), found once in Start

    int dodgeRequest; // set in Update when Q (-1, left) or E (+1, right) is pressed, used up in the next FixedUpdate, 0 = no request
    int dodgeDirection; // which way the current burst pushes: -1 = left, +1 = right
    float dodgeTimeLeft; // seconds of side thrust left in the current burst, 0 = not dodging
    float dodgeCooldownLeft; // seconds until the next dodge is allowed, 0 or less = ready
    float dodgeSlideLeft; // seconds left where grip is paused after a dodge

    float boostMeter = 1f; // boost fuel, 0 = empty, 1 = full. Starts full
    bool boosting; // true during physics steps where the boost is firing (used by the speed cap and the readout)
    bool braking; // true while Space is held (for the readout)
    float assistStrength; // 0 = assist off (near a planet), 1 = full assist (open space), in between while fading. Saved for the readout

    ShipState state; // defining variable state as a data type ShipState

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        state.position = new Vector2(transform.position.x, transform.position.z); // Initialize the position of the ship to the current position of the GameObject in 2D space
        state.velocity = Vector2.zero; // Initialize the velocity of the ship to zero
        state.heading = transform.eulerAngles.y * Mathf.Deg2Rad; // Initialize the heading of the ship to the current rotation of the GameObject in radians
        state.fuel = startFuel; // full tank
        state.mass = dryMass + cargoMass + state.fuel; // total mass, the number a = F / m uses

        moveAction = InputSystem.actions.FindAction("Move"); // look up the "Move" action once and keep it, like self.move_action = actions["Move"] in Python

        // Find every planet and copy its numbers into the bodies array. Planets don't move, so doing this once is enough
        Planet[] planets = FindObjectsByType<Planet>(); // every object in the scene with a Planet script, in any order
        bodies = new GravityBody[planets.Length]; // an array with one empty slot per planet, like [None] * len(planets)
        for (int i = 0; i < planets.Length; i++) // like "for i in range(len(planets))"
        {
            bodies[i].position = planets[i].Position2D;
            bodies[i].gm = planets[i].GM;
            bodies[i].influenceRadius = planets[i].influenceRadius;
        }

        // Step 4.5 test: put the ship orbitRadius to the planet's right (+x), moving straight "up" (+z) at exactly circular-orbit speed
        if (startInOrbit && orbitPlanet != null)
        {
            float speed = Mathf.Sqrt(orbitPlanet.GM / orbitRadius); // circular-orbit speed v = √(GM/r): gravity's pull is exactly enough to bend the path into a circle
            state.position = orbitPlanet.Position2D + new Vector2(orbitRadius, 0f); // start to the planet's right
            state.velocity = new Vector2(0f, speed); // moving sideways, at 90° to the line from the planet (so the ship orbits anticlockwise seen from above)
            state.heading = 0f; // nose facing +z, the same way the ship is moving
        }
    }

    // Physics step: takes a copy of the state, moves it forward by deltaTime seconds, and returns the new state (like a Python function that returns a new object)
    // PURE PHYSICS ONLY: no flight assist in here, so the trajectory line (step 7) and the validation (step 6) predict exactly what real physics does
    ShipState Step(ShipState state, Vector2 force, float deltaTime, GravityBody[] bodies)
    {
        Vector2 acceleration = force / state.mass; // a = F / m, Vector2 because acceleration has a direction

        // Gravity: add the pull of every planet. It's an acceleration, not a force, so the ship's mass doesn't matter (a feather and a hammer fall the same)
        foreach (GravityBody body in bodies) // like "for body in bodies:" in Python
        {
            Vector2 d = body.position - state.position; // arrow from the ship to the planet's centre
            float r = d.magnitude; // distance to the planet's centre
            if (r < 0.01f) continue; // exactly at the centre the pull is infinite (divide by zero), so skip. The real crash check comes in step 9
            acceleration += body.gm * d / (r * r * r); // GM·d/|d|³: size GM/r² (d/r is length 1, so GM/r² · d/r = GM·d/r³), pointing at the planet
        }

        state.velocity += acceleration * deltaTime; // v += a * dt, update velocity first (semi-implicit Euler)
        state.position += state.velocity * deltaTime; // x += v * dt, using the NEW velocity
        return state; // hand back the updated copy, the real state only changes if the caller saves it
    }

    // Called by Unity 50 times a second (every 0.02 s), name must be spelled exactly like this
    void FixedUpdate()
    {
        float dt = Time.fixedDeltaTime; // length of one physics step, 0.02 s, saved in a short name because it's used more than once

        Vector2 move = moveAction.ReadValue<Vector2>(); // read the keys: move.x = A/D (-1 to 1), move.y = W/S (-1 to 1), <Vector2> says what type we expect back

        // HELD keys can be read here (isPressed = "is it down right now"). Only quick TAPS like Q/E need Update, see below
        bool shiftHeld = Keyboard.current != null && Keyboard.current.leftShiftKey.isPressed; // "&&" stops early if there's no keyboard, like Python's "and"
        braking = Keyboard.current != null && Keyboard.current.spaceKey.isPressed;

        state.heading += move.x * turnSpeed * dt; // turning: D (+1) increases the heading = turns clockwise seen from above = right, A (-1) turns left

        Vector2 forward = new Vector2(Mathf.Sin(state.heading), Mathf.Cos(state.heading)); // direction the nose points, length 1: heading 0 gives (0, 1) = world +z, heading 90° gives (1, 0) = world +x
        Vector2 force = forward * move.y * thrustForce; // W pushes along the nose, S pushes backwards, nothing pressed = zero force

        // Boost: fires while Shift is held AND there's fuel in the meter. Refills only when Shift is let go, so you can't hold it on an empty meter
        boosting = shiftHeld && boostMeter > 0f;
        if (boosting)
        {
            force += forward * boostForce; // extra push along the nose, on top of W
            boostMeter -= boostDrain * dt; // use up fuel
        }
        else if (!shiftHeld) // "!" means "not", like Python's "not"
        {
            boostMeter += boostRecharge * dt; // refill
        }
        boostMeter = Mathf.Clamp01(boostMeter); // keep it between 0 and 1, like max(0, min(1, x)) in Python

        // Brake: a force pointing backwards along your velocity (not your nose), so it always slows you whichever way you're sliding
        float speed = state.velocity.magnitude;
        if (braking && speed > 0.01f)
        {
            float stopForce = state.mass * speed / dt; // the force that would stop you in exactly one step (F = m·Δv/Δt). Never push harder than this, or the brake would fling you backwards
            force -= state.velocity.normalized * Mathf.Min(brakeForce, stopForce); // .normalized = same direction, length 1. Mathf.Min is Python's min()
        }

        // Dodge: start a new burst if Q/E was pressed and the cooldown is over
        if (dodgeRequest != 0 && dodgeCooldownLeft <= 0f)
        {
            dodgeDirection = dodgeRequest; // remember which way this burst pushes
            dodgeTimeLeft = dodgeDuration; // fire the side thruster for the next dodgeDuration seconds
            dodgeCooldownLeft = dodgeCooldown; // and block the next dodge for dodgeCooldown seconds
            dodgeSlideLeft = dodgeSlideTime; // and pause grip, so the sideways kick actually moves you sideways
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

        // Fuel: every thruster (engine, boost, brake, dodge) burns fuel in proportion to how hard it pushes. Gravity is free, it isn't our engine
        float fuelNeeded = force.magnitude / exhaustSpeed * dt; // kg this step: burn rate (force / exhaustSpeed, in kg/s) times dt. Same idea as a real rocket: F = burn rate · exhaust speed
        if (fuelNeeded > state.fuel) // not enough left for the full push
        {
            force *= state.fuel / fuelNeeded; // shrink the push to what the last drops can pay for (0 when the tank is empty, so thrust stops)
            fuelNeeded = state.fuel; // and burn exactly what's left
        }
        state.fuel -= fuelNeeded; // use it up
        state.mass = dryMass + cargoMass + state.fuel; // recalculate total mass: lighter ship -> same force gives MORE acceleration in Step (a = F / m)

        state = Step(state, force, dt, bodies); // run physics with the engine force and every planet's gravity, and SAVE the result

        bool coasting = move.y <= 0f && !boosting; // "not holding W and not boosting" = drag should slow you down
        ApplyFlightAssist(dt, forward, coasting); // arcade handling on top of the physics (does nothing near planets)
        dodgeSlideLeft -= dt; // count the grip pause down

        transform.position = new Vector3(state.position.x, transform.position.y, state.position.y); // copy physics position onto the cube, state .y goes into world z, height stays the same
        transform.rotation = Quaternion.Euler(0f, state.heading * Mathf.Rad2Deg, 0f); // turn the cube to face the heading, converted from radians back to degrees, only around the up (y) axis
    }

    // Arcade handling: grip, drag and a speed cap. Runs AFTER Step and changes state.velocity directly.
    // Kept outside Step on purpose, so Step stays pure physics (see the comment above Step)
    void ApplyFlightAssist(float dt, Vector2 forward, bool coasting)
    {
        // 1. How strong is the assist here? 1 in open space, fading to 0 as you get within a planet's influenceRadius
        assistStrength = flightAssist ? 1f : 0f; // start at full (or zero if switched off in the Inspector)
        foreach (GravityBody body in bodies)
        {
            float r = (body.position - state.position).magnitude; // distance to this planet
            float strengthHere = Mathf.InverseLerp(body.influenceRadius, body.influenceRadius + assistFadeWidth, r); // 0 inside influenceRadius, 1 past influenceRadius + fadeWidth, a straight-line blend between (like numpy.interp clamped to 0..1)
            assistStrength = Mathf.Min(assistStrength, strengthHere); // the closest planet wins: the weakest value is kept
        }
        if (assistStrength <= 0f) return; // near a planet: real physics only, leave the velocity alone

        float speed = state.velocity.magnitude;
        if (speed < 0.01f) return; // standing still, nothing to steer or slow (and normalizing a zero vector would give garbage)

        // 2. Grip ("train tracks"): swing the velocity round to point where the nose points, keeping the same speed. Paused just after a dodge
        if (dodgeSlideLeft <= 0f)
        {
            Vector2 target = Vector2.Dot(state.velocity, forward) >= 0f ? forward : -forward; // moving roughly forwards: follow the nose. Reversing (S): follow the tail instead, so reversing doesn't flip you round
            float maxTurn = grip * assistStrength * dt; // the most the velocity can rotate this step, in radians
            state.velocity = Vector3.RotateTowards(state.velocity, target * speed, maxTurn, 0f); // rotate towards the target by at most maxTurn, 0f = don't change the length. Vector2 converts to/from Vector3 automatically
        }

        // 3. Drag: when W isn't held, shrink the speed a bit each step. e^(-drag·dt) is the same slowdown however many steps per second we run
        if (coasting)
        {
            state.velocity *= Mathf.Exp(-coastDrag * assistStrength * dt); // like v *= math.exp(-k * dt) in Python
        }

        // 4. Speed cap: if you're over the limit, take the extra speed away gradually (not instantly, so ending a boost feels smooth)
        float cap = boosting ? boostMaxSpeed : maxSpeed;
        speed = state.velocity.magnitude; // re-measure, grip and drag may have changed it
        if (speed > cap)
        {
            float newSpeed = Mathf.MoveTowards(speed, cap, overSpeedSlowdown * dt); // step speed towards cap by at most overSpeedSlowdown·dt
            state.velocity = state.velocity.normalized * newSpeed; // same direction, new length
        }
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

        // Orbit info for the first planet: how far away it is, and how fast you'd need to go to circle it at that distance
        if (bodies != null && bodies.Length > 0)
        {
            float r = (bodies[0].position - state.position).magnitude; // distance to its centre
            float circularSpeed = Mathf.Sqrt(bodies[0].gm / r); // √(GM/r): the speed for a circular orbit at this distance
            GUI.Label(new Rect(10, 110, 500, 25), $"Planet distance: {r:F1}   Orbit speed here: {circularSpeed:F1} units/s");
        }

        GUI.Label(new Rect(10, 135, 500, 25), $"Boost: {boostMeter * 100f:F0}%{(boosting ? "  BOOSTING" : "")}{(braking ? "  BRAKING" : "")}"); // {boostMeter * 100f:F0} = percent with no decimals
        GUI.Label(new Rect(10, 160, 500, 25), $"Flight assist: {assistStrength * 100f:F0}%"); // 0% = near a planet, pure physics
        GUI.Label(new Rect(10, 185, 500, 25), $"Fuel: {state.fuel:F1} kg ({state.fuel / startFuel * 100f:F0}%)   Mass: {state.mass:F1} kg"); // fuel in kg and as a percent of a full tank
        GUI.Label(new Rect(10, 210, 500, 25), $"Engine accel: {thrustForce / state.mass:F1} units/s²"); // a = F / m for the main engine right now: watch it climb as fuel burns
    }
}
