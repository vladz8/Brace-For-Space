using UnityEngine;



public class Health : MonoBehaviour
{
    public int maxHealth = 20; 
    public Color flashColor = Color.red; 
    public float flashTime = 0.08f; 

    int health; 
    float flashLeft; 
    Renderer rend; 
    Color normalColor; 

    
    void Start()
    {
        health = maxHealth; 
        rend = GetComponentInChildren<Renderer>(); 
        normalColor = rend.material.color; 
    }

    
    public void TakeDamage(int amount)
    {
        health -= amount; 
        flashLeft = flashTime; 
        if (health <= 0) Destroy(gameObject); 
    }

    
    void Update()
    {
        flashLeft -= Time.deltaTime; 
        rend.material.color = flashLeft > 0f ? flashColor : normalColor; 
    }
}
