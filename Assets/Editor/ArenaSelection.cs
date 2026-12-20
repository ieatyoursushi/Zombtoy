using UnityEditor;
using Room = Zombtoy.Arena.ArenaLayout.Room;

// Session-scoped, so an experiment cannot change the player build or another checkout.
static class ArenaSelection
{
    const string Menu = "Tools/Zombtoy/Next Level1/";
    const string Key = "Zombtoy.Level1";
    const string Open = Menu + "Mostly Open";
    const string Cover = Menu + "Distributed Cover";
    const string Original = Menu + "Original";

    [MenuItem(Open)] static void SelectOpen() => SessionState.SetInt(Key, (int)Room.MostlyOpen);
    [MenuItem(Cover)] static void SelectCover() => SessionState.SetInt(Key, (int)Room.DistributedCover);
    [MenuItem(Original)] static void SelectOriginal() => SessionState.SetInt(Key, (int)Room.Original);

    [MenuItem(Open, true), MenuItem(Cover, true), MenuItem(Original, true)]
    static bool Validate()
    {
        var next = (Room)SessionState.GetInt(Key, 0);
        UnityEditor.Menu.SetChecked(Open, next == Room.MostlyOpen);
        UnityEditor.Menu.SetChecked(Cover, next == Room.DistributedCover);
        UnityEditor.Menu.SetChecked(Original, next == Room.Original);
        return true;
    }
}
