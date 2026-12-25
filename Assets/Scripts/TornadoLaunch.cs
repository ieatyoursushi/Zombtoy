using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
public class TornadoLaunch : MonoBehaviour {
    public GameObject Tornado;
    public float coolDown;
    public float timer;
    public GameObject Slider;
    PlayerHealth playerHealth;
    // Use this for initialization
 
    private void Awake()
    {
        playerHealth = GameObject.Find("Player").GetComponent<PlayerHealth>();
        if (playerHealth.TryGetComponent<WeaponInventory>(out _))
        {
            // Level1 migrates the existing scene tank and has just one spell input handler.
            var book = playerHealth.gameObject.AddComponent<SpellBook>();
            book.Initialize(EquipmentCatalog.Current, Slider);
            enabled = false;
        }
        else EnemyHealth.Defeated += LegacyKill;

    }
    void LegacyKill(EnemyHealth enemy) => SetCoolDown(timer + enemy.coolDownReducer);
    void OnDestroy() => EnemyHealth.Defeated -= LegacyKill;
    public void SetCoolDown(float coolDownReducer)
    {
        this.timer = coolDownReducer;
        
    }
    void Start () {
        Slider.GetComponent<Slider>().maxValue = coolDown;
	}
	
	// Update is called once per frame
	void Update () {
        timer += Time.deltaTime;
        if (!playerHealth.isDead)
        {
            Slider.GetComponent<Slider>().value = timer;
        }
		if(Input.GetButtonDown("Fire2") && timer > coolDown && Time.timeScale != 0 && !playerHealth.isDead)
        {
            Shoot();
        }
        if(timer >= coolDown)
        {
            
        } else
        {
             
        }
	}
    public void Shoot()
    {
        timer = 0f;
        Instantiate(Tornado, transform.position, transform.rotation);
    
    }
}
 
 
