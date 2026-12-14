using UnityEngine;
using UnityEngine.InputSystem; 




public class ShipFocus : MonoBehaviour
{
    public float slowTimeScale = 0.3f; 
    public float playerSpeed = 0.7f; 
    public float duration = 3f; 
    public float cooldown = 20f; 

    public bool IsActive { get; private set; } 

    
    
    public float PlayerDeltaTime => IsActive ? Time.unscaledDeltaTime * playerSpeed : Time.deltaTime;

    InputAction focusAction; 
    float timeLeft; 
    float cooldownLeft; 
    float normalFixedDeltaTime; 

    
    void Awake()
    {
        normalFixedDeltaTime = Time.fixedDeltaTime; 
    }

    
    void Start()
    {
        focusAction = InputSystem.actions.FindAction("Focus"); 
    }

    
    void Update()
    {
        
        float dt = Time.unscaledDeltaTime;

        if (IsActive)
        {
            timeLeft -= dt; 
            if (timeLeft <= 0f) EndFocus(); 
        }
        else
        {
            cooldownLeft = Mathf.Max(cooldownLeft - dt, 0f); 
            if (focusAction.WasPressedThisFrame() && cooldownLeft <= 0f) 
            {
                IsActive = true;
                timeLeft = duration;
                Time.timeScale = slowTimeScale; 
                Time.fixedDeltaTime = normalFixedDeltaTime * slowTimeScale; 
            }
        }
    }

    
    void EndFocus()
    {
        IsActive = false;
        Time.timeScale = 1f; 
        Time.fixedDeltaTime = normalFixedDeltaTime; 
        cooldownLeft = cooldown; 
    }

    
    
    void OnDisable()
    {
        Time.timeScale = 1f;
        Time.fixedDeltaTime = normalFixedDeltaTime;
    }

    
    void OnGUI()
    {
        GUI.skin.label.fontSize = 20; 
        string text = IsActive ? $"ON, {timeLeft:F1} s left" : (cooldownLeft > 0f ? $"recharging, {cooldownLeft:F0} s" : "ready (E)"); 
        GUI.Label(new Rect(10, 160, 500, 25), $"Focus: {text}");
    }
}
