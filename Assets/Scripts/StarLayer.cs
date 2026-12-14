using UnityEngine;




[RequireComponent(typeof(ParticleSystem))] 
public class StarLayer : MonoBehaviour
{
    public float speed = 7f; 
    public float size = 0.35f; 
    [Range(0f, 1f)] public float brightness = 0.7f; 
    public int starCount = 300; 
    public float width = 240f; 
    public float length = 130f; 

    ParticleSystem ps; 
    ParticleSystem.Particle[] stars; 

    
    void Start()
    {
        ps = GetComponent<ParticleSystem>(); 

        
        ParticleSystem.EmissionModule emission = ps.emission; 
        emission.enabled = false; 
        ParticleSystem.MainModule main = ps.main; 
        main.maxParticles = starCount; 

        
        GetComponent<ParticleSystemRenderer>().material = new Material(Shader.Find("Sprites/Default"));

        stars = new ParticleSystem.Particle[starCount]; 
        for (int i = 0; i < starCount; i++) 
        {
            stars[i].position = new Vector3(Random.Range(-width / 2f, width / 2f), 0f, Random.Range(-length / 2f, length / 2f)); 
            stars[i].startSize = Random.Range(size * 0.5f, size); 
            stars[i].startColor = new Color(1f, 1f, 1f, brightness); 
            stars[i].startLifetime = 1000f; 
            stars[i].remainingLifetime = 1000f; 
        }
    }

    
    void Update()
    {
        float step = speed * Time.deltaTime; 
        for (int i = 0; i < starCount; i++)
        {
            Vector3 p = stars[i].position; 
            p.z -= step; 
            if (p.z < -length / 2f) 
            {
                p.z += length; 
                p.x = Random.Range(-width / 2f, width / 2f); 
            }
            stars[i].position = p; 
        }
        ps.SetParticles(stars, starCount); 
    }
}
