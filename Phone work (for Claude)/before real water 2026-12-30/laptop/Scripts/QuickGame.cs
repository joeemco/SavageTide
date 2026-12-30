using UnityEngine;

// A quick game is one race, just for fun. It does not change your division. The lesson is the same, but you are alone and you learn the keys.
public static class QuickGame
{
    public static bool on, lesson;
    public static int division, seed = 5;
    public static bool Any { get { return on || lesson; } }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    public static void Off() { on = lesson = false; }

    public static void Start(int hard) { on = true; lesson = false; division = hard; NewRoute(); }
    public static void StartLesson() { on = false; lesson = true; division = 0; seed = 11; }
    public static void NewRoute() { seed = Random.Range(1, 9999); }
}
