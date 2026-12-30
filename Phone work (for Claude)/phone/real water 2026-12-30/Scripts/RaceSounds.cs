using System.Collections.Generic;
using UnityEngine;

// All the sounds in a race: motors, water, and the fans who cheer louder when you come closer.
public class RaceSounds : MonoBehaviour
{
    RaceManager race;
    AudioSource engine, water, jet, crowd, cheer, shout, effects;
    float roarTime;
    readonly List<AudioSource> others = new List<AudioSource>();
    readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
    AudioClip low, high;
    bool wasBoosting;

    AudioSource Loop(GameObject where, AudioClip clip, float loud, bool near)
    {
        AudioSource one = where.AddComponent<AudioSource>();
        one.clip = clip;
        one.loop = true;
        one.volume = loud;
        one.spatialBlend = near ? 1f : 0f;
        one.minDistance = 5f;
        one.maxDistance = 70f;
        one.rolloffMode = AudioRolloffMode.Linear;
        one.dopplerLevel = 0f;
        if (clip != null) { one.Play(); one.time = Random.value * clip.length * 0.9f; }
        return one;
    }

    public void Begin(RaceManager race)
    {
        this.race = race;
        AudioClip motor = SoundMaker.Engine(), splash = SoundMaker.Splash(), crash = SoundMaker.Crash();
        clips["splash"] = splash; clips["bad trick"] = splash; clips["crash"] = crash; clips["wall"] = crash;
        clips["sky"] = SoundMaker.Whoosh(); clips["stunt"] = SoundMaker.Buy(); clips["coin"] = SoundMaker.CoinSound(); clips["pad"] = clips["boost"] = SoundMaker.Boost(); clips["trick"] = SoundMaker.Beep(1568f, 0.22f);
        low = SoundMaker.Beep(523f, 0.28f); high = SoundMaker.Beep(1046f, 0.7f);
        engine = Loop(gameObject, motor, 0.3f, false);
        water = Loop(gameObject, SoundMaker.Water(), 0f, false);
        jet = Loop(gameObject, race.jetSound, 0f, false);
        shout = gameObject.AddComponent<AudioSource>();
        crowd = Loop(gameObject, race.crowdSound, 0f, false);
        cheer = Loop(gameObject, race.cheerSound, 0f, false);
        effects = gameObject.AddComponent<AudioSource>();
        for (int i = 1; i < race.bikes.Count; i++) others.Add(Loop(race.bikes[i].gameObject, motor, 0.35f, true));
    }

    void Update()
    {
        if (race == null) return;
        WaterBike you = race.You;
        float fast = you.speed / 40f, soft = race.over ? 0.25f : 1f;
        engine.pitch = Mathf.Lerp(engine.pitch, 0.65f + fast * 1.15f + (you.boosting ? 0.25f : 0f) + (you.inAir ? 0.22f : 0f) + you.gas * 0.1f, Time.deltaTime * 6f);
        engine.volume = (0.12f + 0.11f * you.gas) * soft;
        water.volume = Mathf.Lerp(water.volume, you.inAir ? 0.05f : Mathf.Clamp01(fast) * 0.42f * soft, Time.deltaTime * 8f);
        jet.volume = Mathf.Lerp(jet.volume, you.inAir ? 0.12f : Mathf.Clamp01(fast) * (you.boosting ? 0.75f : 0.55f) * soft, Time.deltaTime * 8f);
        jet.pitch = 0.8f + fast * 0.3f + (you.boosting ? 0.12f : 0f);
        water.pitch = 0.85f + fast * 0.35f;
        for (int i = 0; i < others.Count; i++) others[i].pitch = 0.7f + race.bikes[i + 1].speed / 42f + i * 0.02f;

        float nearest = 999f;
        foreach (Vector3 spot in race.map.standSpots) nearest = Mathf.Min(nearest, (spot - you.transform.position).sqrMagnitude);
        float close = Mathf.Clamp01(1f - (Mathf.Sqrt(nearest) - 18f) / 130f);
        crowd.volume = Mathf.Lerp(crowd.volume, 0.10f + close * 0.75f, Time.deltaTime * 2.5f);
        cheer.volume = Mathf.Lerp(cheer.volume, close * (race.racing ? 1f : 0.45f), Time.deltaTime * 2.5f);
        if (you.boosting && !wasBoosting) Play("boost", 0.6f);
        wasBoosting = you.boosting;
    }

    public void Play(string what, float loud)
    {
        if (!clips.TryGetValue(what, out AudioClip clip)) return;
        effects.PlayOneShot(clip, loud * (what == "splash" ? 0.5f : what == "coin" ? 0.32f : what == "trick" ? 0.3f : 0.55f));
    }

    // Everybody shouts! Louder when you are close to the fans.
    public void Roar()
    {
        if (race.roars == null || race.roars.Length == 0 || Time.time < roarTime) return;
        roarTime = Time.time + 1.5f;
        shout.PlayOneShot(race.roars[Random.Range(0, race.roars.Length)], 0.95f);
    }

    public void Count(int number) { effects.PlayOneShot(number == 0 ? high : low, 0.4f); }

    public void Win() { if (race.cheerSound != null) effects.PlayOneShot(race.cheerSound, 0.9f); }
}
