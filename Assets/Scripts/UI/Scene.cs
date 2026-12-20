using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using Zombtoy.Arena;
public class Scene : MonoBehaviour {

	// Use this for initialization
	void Start () {
        Cursor.lockState = CursorLockMode.None;
        if (SceneManager.GetActiveScene().name == "Menu 4")
            GameTestingMenu.Mount(GetComponent<Canvas>());
	}
    public void GameScene()
    {
        SceneManager.LoadScene(6);
    }
    public void MenuScene()
    {
        SceneManager.LoadScene(0);
    }
    public void isometric()
    {
        ArenaRun.Play(ArenaRun.LaunchOverride());
    }
    public void firstPerson()
    {
        SceneManager.LoadScene(5);
    }
    void Update () {
		
	}
}
