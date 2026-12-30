using UnityEngine;

public class PlayerMovement : MonoBehaviour
{
    public float speed = 6f; //how fast is the player
    WeaponInventory equipment;
    PlayerHealth health;
    public float EffectiveSpeed => health && health.Frozen ? 0 : speed * (equipment && equipment.enabled ? equipment.MovementScale : 1);
    private Animator anim; // reference the animator controller
    private Vector3 movement; //store movement we want to apply to player
    private Rigidbody playerRigidbody; //reference to rigidbody component
    private int floorMask;
    private float camRayLength = 100f;
    public bool walking;
    //fires as soon as the game "wakes up" or starts no matter if the script is enabled or not
	//Can be declared as public and the components dragged in
	void Awake(){
		//set up references
		playerRigidbody = GetComponent<Rigidbody>(); //Set the variable playerRigidbody variable to be the rigidbody of the player
        equipment = GetComponent<WeaponInventory>();
        health = GetComponent<PlayerHealth>();
        anim = GetComponent<Animator>(); //sets anim to be the animatorcontroller on the player
        floorMask = LayerMask.GetMask("Floor");
        //fps cap
        //QualitySettings.vSyncCount = 0;
        //Application.targetFrameRate = 120;
	}
    //Fires every physics update
	void FixedUpdate(){
		//Show input manager to explain this
		float h = Input.GetAxisRaw ("Horizontal"); //Get raw input so there is no acceleration, he just moves. We are getting the input from the buttons mapped to be horizontal input
		float v = Input.GetAxisRaw ("Vertical");
		//call the functions
        if (ArenaTouch.Current)
        {
            Vector2 stick=ArenaTouch.Current.Motion;
            Vector3 view=Vector3.ProjectOnPlane(Camera.main.transform.forward,Vector3.up).normalized;
            Vector3 world=view*stick.y+Vector3.Cross(Vector3.up,view)*stick.x;
            h=world.x;
            v=world.z;
        }
        if (health && health.Frozen) h = v = 0;
        Move (h, v);
        Turning ();
        Animating(h, v);
	}
    
    public Vector3 CursorDirection() => CursorOffset().normalized;

    public Vector3 CursorOffset()
    {
        var touch=ArenaTouch.Current;
        if (touch && !touch.HasAim) return transform.forward * camRayLength;
        var ray = Camera.main.ScreenPointToRay(touch ? (Vector3)touch.Aim : Input.mousePosition);
        if (Physics.Raycast(ray, out var hit, camRayLength, floorMask))
        {
            var aim = hit.point - playerRigidbody.position;
            aim.y = 0;
            if (aim.sqrMagnitude > .0001f) return aim;
        }
        return transform.forward * camRayLength;
    }

    void Turning() => playerRigidbody.MoveRotation(Quaternion.LookRotation(CursorDirection()));

    void Move(float h, float v){
		movement.Set (h, 0f, v); //sets the movement vector
		//normalize the diagonal vector so that it's length is not greater than the length of the vector in either direction (so they don't get a speed boost by goind diaganol)
		movement = Vector3.ClampMagnitude(movement,1) * EffectiveSpeed * Time.deltaTime; //multiply by speed and time.delta time so it moves a distance every second not every fixed update (.02 of a second)
		// A dash can move the body before the Transform catches up.
        playerRigidbody.MovePosition(playerRigidbody.position + movement);
	}

    //create an animate function
	void Animating(float h, float v){
        walking = h != 0f || v != 0f; //sets walking to true if h or v is not zero
        anim.SetBool("IsWalking", walking); // set the animater controller condition of iswalking to true or false
	}
}
