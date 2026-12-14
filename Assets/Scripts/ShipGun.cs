using UnityEngine;
using UnityEngine.InputSystem; 



public class ShipGun : MonoBehaviour
{
    public Bullet bulletPrefab; 
    public float fireRate = 10f; 
    public float muzzleDistance = 2.5f; 

    InputAction attackAction; 
    Camera cam; 
    ShipFocus focus; 
    Vector3 aimDirection = Vector3.forward; 
    float cooldownLeft; 

    
    void Start()
    {
        attackAction = InputSystem.actions.FindAction("Attack"); 
        cam = Camera.main; 
        focus = GetComponent<ShipFocus>(); 
    }

    
    void Update()
    {
        float dt = focus != null ? focus.PlayerDeltaTime : Time.deltaTime; 

        
        if (Mouse.current != null) 
        {
            Vector2 mouse = Mouse.current.position.ReadValue(); 
            Ray ray = cam.ScreenPointToRay(mouse); 
            float t = (transform.position.y - ray.origin.y) / ray.direction.y; 
            Vector3 aimPoint = ray.origin + ray.direction * t; 
            Vector3 toAim = aimPoint - transform.position; 
            toAim.y = 0f; 
            if (toAim.magnitude > 0.5f) aimDirection = toAim.normalized; 
        }

        
        cooldownLeft = Mathf.Max(cooldownLeft - dt, 0f); 
        if (attackAction.IsPressed() && cooldownLeft <= 0f) 
        {
            Fire();
            cooldownLeft = 1f / fireRate; 
        }
    }

    
    void Fire()
    {
        Vector3 spawnPoint = transform.position + aimDirection * muzzleDistance; 
        Quaternion rotation = Quaternion.LookRotation(aimDirection); 
        Bullet bullet = Instantiate(bulletPrefab, spawnPoint, rotation); 
        bullet.focus = focus; 
    }
}
