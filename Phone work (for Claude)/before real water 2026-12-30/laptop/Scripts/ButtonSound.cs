using UnityEngine;
using UnityEngine.EventSystems;

// Every button makes a tick when the mouse comes, and a deep 'thump' when you press it.
public class ButtonSound : MonoBehaviour, IPointerEnterHandler, IPointerDownHandler
{
    static AudioSource speaker;
    static AudioClip hover, press;

    static void Play(ref AudioClip clip, System.Func<AudioClip> make, float loud)
    {
        if (speaker == null)
        {
            speaker = new GameObject("Button Speaker").AddComponent<AudioSource>();
            speaker.ignoreListenerPause = true; // it also works while the race is paused
            DontDestroyOnLoad(speaker.gameObject);
        }
        if (clip == null) clip = make();
        speaker.PlayOneShot(clip, loud);
    }

    bool Works() { UnityEngine.UI.Button button = GetComponent<UnityEngine.UI.Button>(); return button == null || button.interactable; }
    public void OnPointerEnter(PointerEventData mouse) { if (Works()) Play(ref hover, SoundMaker.Hover, 0.22f); }
    public void OnPointerDown(PointerEventData mouse) { if (Works()) Play(ref press, SoundMaker.Press, 0.6f); }
}
