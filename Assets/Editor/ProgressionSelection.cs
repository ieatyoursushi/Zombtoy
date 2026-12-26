using UnityEditor;
using Zombtoy.Arena;

static class ProgressionSelection
{
    const string Root = "Tools/Zombtoy/Next progression/";
    const string Key = "Zombtoy.Progression";
    const string Hybrid = Root + "1  Hybrid";
    const string Continuous = Root + "2  Continuous";
    const string Waves = Root + "3  Numbered Waves";
    const string Adaptive = Root + "4  Adaptive";

    [MenuItem(Hybrid)] static void SelectHybrid() => SessionState.SetInt(Key, 1);
    [MenuItem(Continuous)] static void SelectContinuous() => SessionState.SetInt(Key, 2);
    [MenuItem(Waves)] static void SelectWaves() => SessionState.SetInt(Key, 3);
    [MenuItem(Adaptive)] static void SelectAdaptive() => SessionState.SetInt(Key, 4);

    [MenuItem(Hybrid, true), MenuItem(Continuous, true), MenuItem(Waves, true), MenuItem(Adaptive, true)]
    static bool Validate()
    {
        int next = SessionState.GetInt(Key, (int)ProgressionMode.Continuous);
        Menu.SetChecked(Hybrid, next == 1);
        Menu.SetChecked(Continuous, next == 2);
        Menu.SetChecked(Waves, next == 3);
        Menu.SetChecked(Adaptive, next == 4);
        return true;
    }
}
