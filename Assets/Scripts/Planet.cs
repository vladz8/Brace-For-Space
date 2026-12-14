using UnityEngine;



public class Planet : MonoBehaviour
{
    public float GM = 2000f; 
    public float radius = 5f; 

    
    void Awake()
    {
        transform.localScale = Vector3.one * radius * 2f; 
    }

    
    public Vector2 Position2D => new Vector2(transform.position.x, transform.position.z); 
}
