using UnityEngine;
using UnityEngine.InputSystem; 




public class ShipMovement : MonoBehaviour
{
    
    public float topSpeed = 8f; 
    public float acceleration = 150f; 

    
    public float turnSpeed = 1080f; 

    
    public Transform model; 
    public float maxTilt = 20f; 
    public float tiltSpeed = 300f; 

    
    public float dashDistance = 12f; 
    public float dashTime = 0.12f; 
    public float dashCooldown = 0.6f; 
    public float dashBuffer = 0.1f; 
    public bool invulnerableWhileDashing = false; 

    InputAction moveAction; 
    InputAction dashAction; 
    Camera cam; 
    MeshRenderer[] parts; 
    ShipFocus focus; 

    Vector2 moveInput; 
    Vector2 velocity; 
    float heading; 
    float targetHeading; 
    float tilt; 
    float shownSpeed; 

    Vector2 dashDirection; 
    float dashTimeLeft; 
    float dashCooldownLeft; 
    float dashBufferLeft; 

    public bool IsDashing => dashTimeLeft > 0f; 
    public bool IsInvulnerable => invulnerableWhileDashing && IsDashing; 

    static readonly float[] Signs = { -1f, 1f }; 

    
    void Start()
    {
        moveAction = InputSystem.actions.FindAction("Move"); 
        dashAction = InputSystem.actions.FindAction("Dash"); 
        cam = Camera.main; 
        parts = GetComponentsInChildren<MeshRenderer>(); 
        focus = GetComponent<ShipFocus>(); 
        heading = transform.eulerAngles.y; 
        targetHeading = heading; 
    }

    
    void Update()
    {
        
        float dt = focus != null ? focus.PlayerDeltaTime : Time.deltaTime; 

        
        moveInput = moveAction.ReadValue<Vector2>(); 
        moveInput = Vector2.ClampMagnitude(moveInput, 1f); 

        
        dashCooldownLeft = Mathf.Max(dashCooldownLeft - dt, 0f); 
        dashBufferLeft = Mathf.Max(dashBufferLeft - dt, 0f);
        if (dashAction.WasPressedThisFrame()) dashBufferLeft = dashBuffer; 
        if (dashBufferLeft > 0f && dashCooldownLeft <= 0f) 
        {
            
            if (moveInput.magnitude > 0.1f) dashDirection = moveInput.normalized; 
            else dashDirection = new Vector2(Mathf.Sin(heading * Mathf.Deg2Rad), Mathf.Cos(heading * Mathf.Deg2Rad)); 
            targetHeading = Mathf.Atan2(dashDirection.x, dashDirection.y) * Mathf.Rad2Deg; 
            dashTimeLeft = dashTime; 
            dashCooldownLeft = dashCooldown; 
            dashBufferLeft = 0f; 
        }

        Vector3 step; 
        if (IsDashing) 
        {
            float dashSpeed = dashDistance / dashTime; 
            float dashDt = Mathf.Min(dt, dashTimeLeft); 
            step = new Vector3(dashDirection.x, 0f, dashDirection.y) * dashSpeed * dashDt; 
            dashTimeLeft -= dashDt;
            if (!IsDashing) velocity = moveInput * topSpeed; 
        }
        else
        {
            
            Vector2 targetVelocity = moveInput * topSpeed; 
            velocity = Vector2.MoveTowards(velocity, targetVelocity, acceleration * dt); 
            step = new Vector3(velocity.x, 0f, velocity.y) * dt; 
        }
        Vector3 newPosition = transform.position + step; 

        
        Rect box = ScreenBox(step); 
        float pushX = 0f, pushY = 0f; 
        if (box.xMin < 0f) pushX = -box.xMin; 
        if (box.xMax > 1f) pushX = 1f - box.xMax; 
        if (box.yMin < 0f) pushY = -box.yMin; 
        if (box.yMax > 1f) pushY = 1f - box.yMax; 
        if (pushX != 0f || pushY != 0f) 
        {
            
            
            if (pushX != 0f && moveInput.x * velocity.x <= 0f) velocity.x = 0f; 
            if (pushY != 0f && moveInput.y * velocity.y <= 0f) velocity.y = 0f;

            Vector3 screenPos = cam.WorldToViewportPoint(newPosition); 
            Ray ray = cam.ViewportPointToRay(new Vector3(screenPos.x + pushX, screenPos.y + pushY, 0f)); 
            float t = (newPosition.y - ray.origin.y) / ray.direction.y; 
            newPosition = ray.origin + ray.direction * t; 
        }
        shownSpeed = dt > 0f ? (newPosition - transform.position).magnitude / dt : 0f; 
        transform.position = newPosition; 

        
        if (moveInput.magnitude > 0.1f && !IsDashing) 
        {
            targetHeading = Mathf.Atan2(moveInput.x, moveInput.y) * Mathf.Rad2Deg; 
        }
        heading = Mathf.MoveTowardsAngle(heading, targetHeading, turnSpeed * dt); 
        transform.rotation = Quaternion.Euler(0f, heading, 0f); 

        
        float turnRemaining = Mathf.DeltaAngle(heading, targetHeading); 
        float targetTilt = Mathf.Clamp(-turnRemaining, -maxTilt, maxTilt); 
        tilt = Mathf.MoveTowards(tilt, targetTilt, tiltSpeed * dt); 
        if (model != null) 
        {
            model.localRotation = Quaternion.Euler(0f, 0f, tilt); 
        }
    }

    
    Rect ScreenBox(Vector3 offset)
    {
        float left = 1f, right = 0f, bottom = 1f, top = 0f; 
        foreach (MeshRenderer part in parts) 
        {
            Bounds b = part.localBounds; 
            foreach (float sx in Signs) 
            foreach (float sy in Signs) 
            foreach (float sz in Signs)
            {
                Vector3 corner = b.center + new Vector3(sx * b.extents.x, sy * b.extents.y, sz * b.extents.z); 
                Vector3 world = part.transform.TransformPoint(corner) + offset; 
                Vector3 screen = cam.WorldToViewportPoint(world); 
                left = Mathf.Min(left, screen.x); 
                right = Mathf.Max(right, screen.x);
                bottom = Mathf.Min(bottom, screen.y);
                top = Mathf.Max(top, screen.y);
            }
        }
        return Rect.MinMaxRect(left, bottom, right, top); 
    }

    
    void OnGUI()
    {
        GUI.skin.label.fontSize = 20; 

        
        GUI.Label(new Rect(10, 10, 500, 25), $"Speed: {shownSpeed:F1} / {topSpeed:F1} units/s");
        GUI.Label(new Rect(10, 35, 500, 25), $"Input: x {moveInput.x:F2}, y {moveInput.y:F2}   length {moveInput.magnitude:F2}"); 
        GUI.Label(new Rect(10, 60, 500, 25), $"Position: x {transform.position.x:F1}, z {transform.position.z:F1}");
        GUI.Label(new Rect(10, 85, 500, 25), $"Facing: {Mathf.Repeat(heading, 360f):F0}°   target {Mathf.Repeat(targetHeading, 360f):F0}°"); 
        GUI.Label(new Rect(10, 110, 500, 25), $"Lean: {tilt:F0}°"); 
        string dashText = IsDashing ? "DASHING" : (dashCooldownLeft > 0f ? $"cooldown {dashCooldownLeft:F2} s" : "ready (Left Shift)"); 
        GUI.Label(new Rect(10, 135, 500, 25), $"Dash: {dashText}");
    }
}
