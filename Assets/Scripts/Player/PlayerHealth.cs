using UnityEngine;
using UnityEngine.UI;
using System.Collections;
using UnityEngine.SceneManagement;
using UnityEngine.Animations;

/// <summary>
/// Player Health System - Now integrated with event system
/// Maintains backwards compatibility while adding new features
/// </summary>
public class PlayerHealth : MonoBehaviour
{
    public int startingHealth = 100;
    public int currentHealth;
    public Slider healthSlider;
    public Image damageImage;
    public AudioClip deathClip;
    public float flashSpeed;
    public Color flashColour = new Color(1f, 0f, 0f, 0.1f);
    public Color healFlashColor = new Color(0f, 1f, 0f, 0.1f);
    public float Stamina = 1f;
    Animator anim;
    AudioSource playerAudio;
    PlayerMovement playerMovement;
    PlayerShooting playerShooting;
    public bool isDead;
    float frozenUntil, weakenedUntil, reduction;
    public bool Frozen => !isDead && Time.time < frozenUntil;
    public float DamageScale => Time.time < weakenedUntil ? 1 - reduction : 1;

    public void Freeze(float seconds, int drain, AudioClip cue)
    {
        if (isDead) return;
        frozenUntil = Mathf.Max(frozenUntil, Time.time + seconds);
        if (TryGetComponent<SpellBook>(out var book))
        {
            book.Drain(drain);
            book.PlayCue(cue);
        }
    }

    public void Weaken(float seconds, float fraction)
    {
        if (isDead || seconds <= 0) return;
        weakenedUntil = Mathf.Max(weakenedUntil, Time.time + seconds);
        reduction = Mathf.Clamp01(fraction);
    }
    bool damaged;
    public GameObject StaminaSlider;
    GameObject StaminaSliderWhole;
    public float sprint_Speed;
    private float default_Speed;
    public bool isSprinting;
    GameObject firstperson;
    public Animator animator;
    CameraMovement cameraMovement;
    void Awake ()
    {
        anim = GetComponent <Animator> ();
        playerAudio = GetComponent <AudioSource> ();
        playerMovement = GetComponent <PlayerMovement> ();
        playerShooting = GetComponentInChildren <PlayerShooting> ();
        currentHealth = startingHealth;
        HealthBar.Configure(healthSlider, startingHealth, currentHealth);
        StaminaSliderWhole = GameObject.Find("StaminaSlider");
        flashSpeed = 0.5f;
    }
    // Events
    public System.Action<int> OnDamageTaken;
    public System.Action<int> OnHealed;
    public System.Action OnPlayerDeath;
    public System.Action OnPlayerRevive;
    
    private void Start()
    {
        if (playerMovement == null)
        {
            cameraMovement = GetComponent<CameraMovement>();
        }
        if (playerMovement != null)
        {
            default_Speed = playerMovement.speed;
        } else
        {
            default_Speed = GetComponent<CameraMovement>().playerSpeed;
        }
        if (playerMovement != null)
        {
            sprint_Speed = playerMovement.speed * 1.20f;
        } else
        {
            sprint_Speed = GetComponent<CameraMovement>().playerSpeed * 1.20f;
        }
        firstperson = GameObject.Find("FirstPerson");
    }
    private void FixedUpdate()
    {
        healthSlider.value = currentHealth; 
    }
    void Update ()
    {
         
        if (damaged)
        {
            damageImage.color = flashColour;
        }
        else
        {
            damageImage.color = Color.Lerp (damageImage.color, Color.clear, flashSpeed * Time.deltaTime);
        }
        
        if(healing)
        {
            damageImage.color = new Color(0f, 1f, 0f, 0.15f);
        } else
        {
            damageImage.color = Color.Lerp(damageImage.color, Color.clear, flashSpeed * Time.deltaTime);
        }
        damaged = false;
        healing = false;
        Sprint();

        StaminaSlider.transform.localScale = new Vector3(Stamina, 1, 1);
        if(StaminaSlider.transform.localScale.x >= 1)
        {
            StaminaSliderWhole.SetActive(false);
        } else
        {
            StaminaSliderWhole.SetActive(true);
        }
    }
    bool healing;
    public void Sprint()
    {
        if (!Frozen && (Input.GetKey(KeyCode.LeftShift) || (ArenaTouch.Current && ArenaTouch.Current.Sprinting)))
        {
            isSprinting = true;
            if (Stamina > 0)
            {
                if (playerMovement != null)
                {
                    playerMovement.speed = Mathf.Lerp(playerMovement.speed, sprint_Speed, 0.2f);
                } else
                {
                    cameraMovement.playerSpeed = Mathf.Lerp(cameraMovement.playerSpeed, sprint_Speed, 0.2f);
                }
                Stamina -= Time.deltaTime * 0.5f;
                animator.speed = 1.25f;
            }
            else if (Stamina <= 0)
            {
                if (playerMovement != null)
                {
                    playerMovement.speed = default_Speed;
                } else
                {
                    cameraMovement.playerSpeed = default_Speed;
                }
                animator.speed = 1f;
            }
        }
        else
        {
            isSprinting = false;
            animator.speed = 1f;
            if (playerMovement != null)
            {
                playerMovement.speed = default_Speed;
            }  else
            {
                GetComponent<CameraMovement>().playerSpeed = default_Speed;
            }
        }
        
        if (!isSprinting && Stamina <= 1)
        {
            Stamina += Time.deltaTime * 0.15f;
        }
    }

    public void Heal(int amount)
    {
        if (isDead || amount <= 0 || currentHealth >= startingHealth)
            return;
            
        healing = true;
        currentHealth += amount;
        
        if(currentHealth >= startingHealth)
        {
            currentHealth = startingHealth;
        }
        
        healthSlider.value = currentHealth;
        
        // Fire events
        OnHealed?.Invoke(amount);
        GameEvents.PlayerHealthChanged(currentHealth);
    }
    public void TakeDamage (int amount, GameObject damageSource = null)
    {
        if (isDead || amount <= 0)
            return;
            
        if (TryGetComponent<SpellActions>(out var spells)) amount = spells.AfterShield(amount);
        amount = Mathf.Min(amount, currentHealth);
        if (amount <= 0) return;
        damaged = true;
        currentHealth -= amount;
        currentHealth = Mathf.Max(0, currentHealth);

        healthSlider.value = currentHealth;
        playerAudio.Play ();

        // Fire events
        OnDamageTaken?.Invoke(amount);
        GameEvents.PlayerHealthChanged(currentHealth);

        if(currentHealth <= 0 && !isDead)
        {
            Death ();
        }
    }

    void Death ()
    {
        isDead = true;

        // Fire events first
        OnPlayerDeath?.Invoke();
        GameEvents.PlayerDeath();

        // Level1 stops the whole inventory through OnPlayerDeath. Level3 still
        // uses the original player shooter.
        if (playerShooting)
        {
            playerShooting.DisableEffects();
            playerShooting.enabled = false;
        }
        anim.SetTrigger ("Die");
        playerAudio.clip = deathClip;
        playerAudio.Play ();
        
        if (playerMovement != null)
        {
            playerMovement.enabled = false;
        } else
        {
            GetComponent<CameraMovement>().enabled = false;
        }
        
        GameObject.Find("Fill").GetComponent<Image>().color = Color.white;
    }

    public void RestartLevel ()
    {
        SceneManager.LoadScene (2);
    }
}
