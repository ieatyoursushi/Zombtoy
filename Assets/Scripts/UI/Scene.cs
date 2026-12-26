using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using Zombtoy.Arena;
public class Scene : MonoBehaviour {
    static bool replayArena;

	// Use this for initialization
	void Start () {
        Cursor.lockState = CursorLockMode.None;
        var scene = SceneManager.GetActiveScene().name;
        if (scene == "Menu 2") Keybinds.Mount(GetComponent<Canvas>());
        if (scene == "Menu 1" && !ArenaRun.Testing)
            MenuSheet.Backdrop(GetComponent<Canvas>().transform, .54f);
        if (SceneManager.GetActiveScene().name == "Menu")
            Armory.Mount(GetComponent<Canvas>());
        if (SceneManager.GetActiveScene().name == "Menu 4")
            GameTestingMenu.Mount(GetComponent<Canvas>());
	}
    public void GameScene()
    {
        if (replayArena && SceneManager.GetActiveScene().name == "Menu 1") isometric();
        else SceneManager.LoadScene(6);
    }
    public void MenuScene()
    {
        SceneManager.LoadScene(0);
    }
    public void isometric()
    {
        replayArena = true;
        ArenaRun.Play(ArenaRun.LaunchOverride());
    }
    public void firstPerson()
    {
        replayArena = false;
        SceneManager.LoadScene(5);
    }
    void Update () {
		
	}
}
