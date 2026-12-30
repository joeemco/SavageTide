using System.Collections.Generic;
using UnityEngine;

// The cheerleaders: yetis with pom-poms who dance on a stage in front of the fans.
// When the racer in 1st place comes past, they jump with their arms up and the crowd cheers very loud.
public class Cheerleaders : MonoBehaviour
{
    const int Groups = 4, InGroup = 5;       // we only make 4 groups. They always go to the stages close to you.
    const float Beat = 0.46f;

    class Group { public Transform root; public YetiRider[] yetis; public Transform[] poms; public MeshRenderer[] poms2; public AudioSource voice; public int stage = -1, colourOf = -1; public float shoutTime = -9f; }

    RaceManager race;
    readonly List<Group> groups = new List<Group>();
    int[] lastLeader;       // who did this stage cheer for? Every stage cheers one time for every leader
    float quiet;
    int turn;
    [HideInInspector] public string lastShout = "";

    public void Begin(RaceManager race)
    {
        this.race = race;
        lastLeader = new int[race.map.stages.Count];
        for (int i = 0; i < lastLeader.Length; i++) lastLeader[i] = -1;
        Mesh pom = PomPom();
        Color[] furs = { new Color(0.96f, 0.97f, 1f), new Color(0.94f, 0.42f, 0.70f), new Color(0.35f, 0.72f, 0.95f) };
        for (int g = 0; g < Mathf.Min(Groups, race.map.stages.Count); g++)
        {
            Group group = new Group { root = new GameObject("Cheerleaders").transform, yetis = new YetiRider[InGroup], poms = new Transform[InGroup * 2], poms2 = new MeshRenderer[InGroup * 2] };
            group.root.SetParent(transform, false);
            for (int i = 0; i < InGroup; i++)
            {
                YetiRider yeti = Instantiate(race.yetiPrefab, group.root).GetComponent<YetiRider>();
                yeti.transform.localPosition = new Vector3((i - 2) * 1.9f, 0f, i % 2 * 0.7f);
                yeti.transform.localScale = Vector3.one * 0.95f;
                yeti.SetFur(furs[(i + g) % 3]);
                yeti.Hair(6);
                yeti.pose = Pose.Stand;
                yeti.lazy = true;
                group.yetis[i] = yeti;
                for (int h = 0; h < 2; h++)
                {
                    GameObject thing = new GameObject("Pom-pom", typeof(MeshFilter), typeof(MeshRenderer));
                    thing.transform.SetParent(group.root, false);
                    thing.GetComponent<MeshFilter>().sharedMesh = pom;
                    group.poms2[i * 2 + h] = thing.GetComponent<MeshRenderer>();
                    group.poms2[i * 2 + h].sharedMaterial = race.vehiclePaint;
                    group.poms[i * 2 + h] = thing.transform;
                }
            }
            group.voice = group.root.gameObject.AddComponent<AudioSource>();
            group.voice.spatialBlend = 0.8f; group.voice.minDistance = 28f; group.voice.maxDistance = 260f; group.voice.rolloffMode = AudioRolloffMode.Linear; group.voice.dopplerLevel = 0f;
            groups.Add(group);
        }
    }

    // A ball of shiny strings.
    static Mesh PomPom()
    {
        Shape clay = new Shape();
        System.Random dice = new System.Random(3);
        for (int i = 0; i < 150; i++)
        {
            float up = 1f - 2f * (i + 0.5f) / 150f, angle = i * 2.39996f, flat = Mathf.Sqrt(1f - up * up);
            Vector3 way = new Vector3(Mathf.Cos(angle) * flat, up, Mathf.Sin(angle) * flat), side = Vector3.Cross(way, Mathf.Abs(up) > 0.9f ? Vector3.right : Vector3.up).normalized;
            float far = 0.20f + 0.09f * (float)dice.NextDouble();
            clay.Paint(i % 3 == 0 ? Color.white : new Color(1f, 1f, 1f, 0f), 0.8f, 0f, 0.1f); // two of three strings get the colour of the leader
            Vector3 a = way * 0.03f, b = way * far * 0.7f + side * 0.02f, c = way * far + Vector3.down * 0.05f;
            clay.Quad(a - side * 0.012f, b - side * 0.02f, b + side * 0.02f, a + side * 0.012f); clay.Triangle(b - side * 0.02f, c, b + side * 0.02f);
            clay.Quad(a + side * 0.012f, b + side * 0.02f, b - side * 0.02f, a - side * 0.012f); clay.Triangle(b + side * 0.02f, c, b - side * 0.02f);
        }
        return clay.ToMesh("Pom-pom");
    }

    public int Leader()
    {
        for (int i = 0; i < race.bikes.Count; i++) if (race.PlaceOf(i) == 1) return i;
        return 0;
    }

    void Update()
    {
        if (race == null || groups.Count == 0) return;
        Vector3 you = race.You.transform.position;
        // Every frame one group looks: is there a stage closer to you where nobody dances?
        turn = (turn + 1) % groups.Count;
        MoveToBestStage(groups[turn], you);

        int leader = Leader();
        Vector3 first = race.bikes[leader].transform.position;
        quiet -= Time.deltaTime;
        foreach (Group group in groups)
        {
            if (group.stage < 0) continue;
            float far = Vector3.Distance(first, group.root.position);
            if (race.racing && far < 62f && lastLeader[group.stage] != leader && quiet < 0f)
            {
                lastLeader[group.stage] = leader;
                Shout(group, leader);
            }
            Dance(group, leader);
        }
    }

    void Shout(Group group, int leader)
    {
        group.shoutTime = Time.time;
        quiet = 2.5f;
        lastShout = "cheer for " + race.racers[leader].name;
        if (race.roars != null && race.roars.Length > 0) group.voice.PlayOneShot(race.roars[Random.Range(0, race.roars.Length)], 0.8f);
    }

    void MoveToBestStage(Group group, Vector3 you)
    {
        if (Time.time - group.shoutTime < 5f) return; // they are still cheering
        int best = -1; float near = 230f;
        for (int i = 0; i < race.map.stages.Count; i++)
        {
            bool busy = false;
            foreach (Group other in groups) if (other != group && other.stage == i) busy = true;
            if (busy) continue;
            Stage one = race.map.stages[i];
            float far = Vector3.Distance(one.spot, you) + (one.distance < race.You.distance - 35f ? 200f : 0f); // behind you nobody sees them
            if (far < near) { near = far; best = i; }
        }
        bool show = best >= 0;
        if (group.root.gameObject.activeSelf != show) group.root.gameObject.SetActive(show);
        if (best == group.stage) return;
        group.stage = best;
        if (show) group.root.SetPositionAndRotation(race.map.stages[best].spot, race.map.stages[best].turn);
    }

    // All five do the same moves, on the beat. Every 4 beats a new move.
    void Dance(Group group, int leader)
    {
        bool seen = false;
        foreach (YetiRider one in group.yetis) seen |= one.body.isVisible;
        if (!seen) return; // nobody looks, so they take a rest
        float wild = Mathf.Clamp01(1.4f - (Time.time - group.shoutTime) / 4f), beat = Time.time / Beat;
        int move = (int)(beat / 4f) % 4;
        float inside = Mathf.PingPong(beat, 1f), swing = Mathf.Sin(beat * Mathf.PI);
        if (group.colourOf != leader) // a new leader: the pom-poms get a new colour
        {
            group.colourOf = leader;
            MaterialPropertyBlock colour = new MaterialPropertyBlock();
            colour.SetColor("_Paint", race.racers[leader].fur);
            foreach (MeshRenderer pom in group.poms2) pom.SetPropertyBlock(colour);
        }
        for (int i = 0; i < InGroup; i++)
        {
            YetiRider yeti = group.yetis[i];
            float hand = i % 2 == 0 ? 1f : -1f;
            Vector3 right, left;
            if (wild > 0.05f) { right = new Vector3(0.62f + 0.14f * swing, 2.42f + 0.10f * inside, 0.1f); left = new Vector3(-0.62f + 0.14f * swing, 2.42f + 0.10f * inside, 0.1f); } // arms up!
            else if (move == 0) { right = new Vector3(0.75f, Mathf.Lerp(1.2f, 2.35f, inside), 0.25f); left = new Vector3(-0.75f, Mathf.Lerp(2.35f, 1.2f, inside), 0.25f); }
            else if (move == 1) { right = new Vector3(Mathf.Lerp(0.95f, 0.25f, inside), 1.55f, 0.42f); left = new Vector3(-Mathf.Lerp(0.95f, 0.25f, inside), 1.55f, 0.42f); }
            else if (move == 2) { right = new Vector3(0.45f + 0.45f * swing * hand, 2.25f, 0.15f); left = new Vector3(-0.45f + 0.45f * swing * hand, 2.25f, 0.15f); }
            else { right = new Vector3(0.6f, 1.9f + 0.35f * Mathf.Cos(beat * Mathf.PI), 0.2f + 0.35f * swing); left = new Vector3(-0.6f, 1.9f - 0.35f * Mathf.Cos(beat * Mathf.PI), 0.2f - 0.35f * swing); }
            Transform me = yeti.transform;
            Vector3 spot = me.localPosition;
            spot.y = Mathf.Abs(Mathf.Sin(beat * Mathf.PI * (wild > 0.05f ? 1f : 0.5f))) * (0.06f + 0.42f * wild);
            me.localPosition = spot;
            me.localRotation = Quaternion.Euler(0f, swing * 14f * (1f - wild), 0f);
            Vector3 r = me.TransformPoint(right), l = me.TransformPoint(left);
            yeti.holdRight = r; yeti.holdLeft = l;
            for (int h = 0; h < 2; h++)
            {
                Transform pom = group.poms[i * 2 + h];
                pom.position = (h == 0 ? r : l) + (h == 0 ? r - me.TransformPoint(new Vector3(0.3f, 1.55f, 0f)) : l - me.TransformPoint(new Vector3(-0.3f, 1.55f, 0f))).normalized * 0.10f;
                pom.localRotation = Quaternion.Euler(swing * 25f, beat * 40f, inside * 30f);
            }
        }
    }
}
