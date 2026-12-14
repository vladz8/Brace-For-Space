using UnityEngine;



public class Bullet : MonoBehaviour
{
    public float speed = 90f; 
    public int damage = 1; 

    [HideInInspector] public ShipFocus focus; 

    Camera cam; 
    bool spent; 

    
    void Start()
    {
        cam = Camera.main;
    }

    
    void Update()
    {
        float dt = focus != null ? focus.PlayerDeltaTime : Time.deltaTime; 
        transform.position += transform.forward * speed * dt; 

        
        Vector3 s = cam.WorldToViewportPoint(transform.position); 
        if (s.x < -0.1f || s.x > 1.1f || s.y < -0.1f || s.y > 1.1f) 
        {
            Destroy(gameObject); 
        }
    }

    
    void OnTriggerEnter(Collider other)
    {
        Health target = other.GetComponentInParent<Health>(); 
        if (spent || target == null) return; 
        spent = true;
        target.TakeDamage(damage); 
        Destroy(gameObject); 
    }
}
