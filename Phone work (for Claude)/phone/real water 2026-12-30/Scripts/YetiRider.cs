using UnityEngine;

public enum Pose { Ride, Stand, Cheer, Wave, Give }

// Moves the arms, the legs and the head of a yeti.
public class YetiRider : MonoBehaviour
{
    public SkinnedMeshRenderer body;
    public Transform hips, spine, head, leftArm, leftHand, rightArm, rightHand, leftLeg, leftShin, rightLeg, rightShin;

    [HideInInspector] public Pose pose = Pose.Ride;
    [HideInInspector] public float lean;    // -1 = left, 1 = right
    [HideInInspector] public float tuck;    // 1 = he makes himself small, for more speed
    [HideInInspector] public float air;     // 1 = he flies through the air
    [HideInInspector] public float party;   // 1 = his arms are up, he is so happy
    [HideInInspector] public float walk;    // 1 = he walks
    [HideInInspector] public float bow;     // 1 = he bends down, so somebody can give him a medal
    [HideInInspector] public Vector3 lookAt; // he turns his head a bit to this side
    [HideInInspector] public Vector3? holdRight, holdLeft; // his hands go to these places (in the world)

    [HideInInspector] public bool lazy;     // nobody sees him? Then he does not have to move

    float clock;
    static readonly int Fur = Shader.PropertyToID("_Fur");

    // The bones of the model, while he stands still.
    const float HipHigh = 0.9f;
    static readonly Vector3 ShoulderToElbow = new Vector3(0.2f, -0.23f, 0f), ElbowToHand = new Vector3(0.18f, -0.50f, 0.02f);
    static readonly Vector3 HipToKnee = new Vector3(0.02f, -0.40f, -0.03f), KneeToFoot = new Vector3(0f, -0.36f, -0.01f);

    public void SetFur(Color colour)
    {
        MaterialPropertyBlock block = new MaterialPropertyBlock();
        block.SetColor(Fur, colour);
        body.SetPropertyBlock(block);
    }

    [Header("Hair: more layers = nicer, but slower")]
    public Material skin;
    public Material[] hair;

    // Gives him real hair. For the ones far away we take only a few layers.
    public void Hair(int layers)
    {
        if (Phone.Light) layers = Mathf.Max(3, (layers + 1) / 2); // a phone gets less hair, or it is too slow
        Material[] all = new Material[1 + layers];
        all[0] = skin;
        for (int i = 0; i < layers; i++) all[i + 1] = hair[Mathf.RoundToInt((i + 1f) / layers * hair.Length) - 1];
        body.sharedMaterials = all;
    }

    void Start() { clock = Random.value * 10f; }

    void LateUpdate()
    {
        if (lazy && !body.isVisible) { clock += Time.deltaTime; return; }
        Move(Time.deltaTime);
    }

    public void Move(float seconds)
    {
        clock += seconds;
        if (pose == Pose.Ride) RidePose(); else StandPose();
    }

    void RidePose()
    {
        Transform me = transform;
        Vector3 L(Vector3 spot) { return me.TransformPoint(spot); }
        float bounce = Mathf.Sin(clock * 9f) * 0.008f;
        float up = air * 0.28f; // in the air he stands up a bit
        hips.localPosition = VehicleMaker.Seat + new Vector3(lean * 0.16f, 0.2f + bounce + up - tuck * 0.03f, -0.02f - tuck * 0.12f);
        hips.rotation = me.rotation * Quaternion.Euler(Mathf.Lerp(12f, 20f, tuck), lean * 6f, -lean * 10f);
        spine.rotation = me.rotation * Quaternion.Euler(Mathf.Lerp(24f, 44f, tuck) - party * 26f, lean * 12f, -lean * 16f);
        head.rotation = me.rotation * Quaternion.Euler(Mathf.Lerp(2f, 6f, tuck), lean * 26f + lookAt.y, -lean * 6f);

        Vector3 grip = VehicleMaker.Grip, foot = VehicleMaker.Foot + Vector3.up * 0.14f;
        Vector3 cheer = new Vector3(0.62f, 2.55f + Mathf.Sin(clock * 11f) * 0.12f, -0.1f);
        float one = Mathf.Clamp01(party * 1.2f);
        Limb(rightArm, rightHand, 1f, ShoulderToElbow, ElbowToHand, holdRight ?? L(Vector3.Lerp(grip, cheer, one)), me.TransformDirection(new Vector3(0.9f, -0.5f, -0.5f)), Vector3.back);
        Limb(leftArm, leftHand, -1f, ShoulderToElbow, ElbowToHand, holdLeft ?? L(Vector3.Lerp(Flip(grip), Flip(cheer), one)), me.TransformDirection(new Vector3(-0.9f, -0.5f, -0.5f)), Vector3.back);
        Limb(rightLeg, rightShin, 1f, HipToKnee, KneeToFoot, L(foot), me.TransformDirection(new Vector3(0.75f, 0.55f, 1f)), Vector3.forward);
        Limb(leftLeg, leftShin, -1f, HipToKnee, KneeToFoot, L(Flip(foot)), me.TransformDirection(new Vector3(-0.75f, 0.55f, 1f)), Vector3.forward);
    }

    void StandPose()
    {
        Transform me = transform;
        Vector3 L(Vector3 spot) { return me.TransformPoint(spot); }
        float jump = pose == Pose.Cheer ? Mathf.Abs(Mathf.Sin(clock * 5.5f)) * 0.34f : 0f, breathe = Mathf.Sin(clock * 1.9f);
        float bend = pose == Pose.Cheer ? Mathf.Max(0f, 0.1f - jump) * 0.9f : 0.02f;
        hips.localPosition = new Vector3(Mathf.Sin(clock * 0.9f) * 0.02f, HipHigh + jump - bend, 0f);
        hips.rotation = me.rotation * Quaternion.Euler(0f, Mathf.Sin(clock * 0.9f) * 3f, 0f);
        spine.rotation = me.rotation * Quaternion.Euler((pose == Pose.Give ? 10f : breathe * 1.2f) + bow * 34f, Mathf.Sin(clock * 0.8f) * 4f, 0f);
        head.rotation = me.rotation * Quaternion.Euler(lookAt.x + breathe * 1.5f, lookAt.y + Mathf.Sin(clock * 0.7f) * 6f, 0f);
        float foot = 0.12f + jump * 0.9f, step = Mathf.Sin(clock * 7.5f) * 0.34f * walk, liftRight = Mathf.Max(0f, Mathf.Cos(clock * 7.5f)) * 0.17f * walk, liftLeft = Mathf.Max(0f, -Mathf.Cos(clock * 7.5f)) * 0.17f * walk;
        Limb(rightLeg, rightShin, 1f, HipToKnee, KneeToFoot, L(new Vector3(Mathf.Lerp(0.24f, 0.17f, walk), foot + liftRight, step - 0.04f)), me.forward, Vector3.forward);
        Limb(leftLeg, leftShin, -1f, HipToKnee, KneeToFoot, L(new Vector3(-Mathf.Lerp(0.24f, 0.17f, walk), foot + liftLeft, -step - 0.04f)), me.forward, Vector3.forward);

        Vector3 down = new Vector3(0.62f, 0.93f + breathe * 0.01f, 0.05f), high = new Vector3(0.55f, 2.32f + jump + Mathf.Sin(clock * 11f) * 0.08f, 0.05f), wave = new Vector3(0.75f + Mathf.Sin(clock * 8f) * 0.16f, 2.1f, 0.12f), give = new Vector3(0.16f, 1.35f, 0.62f);
        Vector3 right = pose == Pose.Cheer ? high : pose == Pose.Wave ? wave : pose == Pose.Give ? give : down, left = pose == Pose.Cheer ? high : pose == Pose.Give ? give : down;
        right.z -= step * 0.9f; left.z += step * 0.9f; // the arms swing when he walks
        Vector3 outside = new Vector3(0.8f, -0.4f, -0.6f);
        Limb(rightArm, rightHand, 1f, ShoulderToElbow, ElbowToHand, holdRight ?? L(right), me.TransformDirection(outside), Vector3.back);
        Limb(leftArm, leftHand, -1f, ShoulderToElbow, ElbowToHand, holdLeft ?? L(Flip(left)), me.TransformDirection(Flip(outside)), Vector3.back);
    }

    static Vector3 Flip(Vector3 spot) { return new Vector3(-spot.x, spot.y, spot.z); }

    // An arm or a leg: two bones. We know where the hand must go, and find out where the elbow must be.
    void Limb(Transform first, Transform second, float hand, Vector3 one, Vector3 two, Vector3 target, Vector3 elbowWay, Vector3 restWay)
    {
        one.x *= hand; two.x *= hand;
        float size = transform.lossyScale.x, a = one.magnitude * size, b = two.magnitude * size;
        Vector3 start = first.position, to = target - start;
        float far = Mathf.Clamp(to.magnitude, Mathf.Abs(a - b) + 0.01f, (a + b) * 0.998f);
        Vector3 way = to.normalized;
        Vector3 out1 = Vector3.ProjectOnPlane(elbowWay, way).normalized;
        float along = (a * a - b * b + far * far) / (2f * far), away = Mathf.Sqrt(Mathf.Max(0f, a * a - along * along));
        Vector3 elbow = start + way * along + out1 * away, end = start + way * far;
        first.rotation = Quaternion.LookRotation(elbow - start, out1) * Quaternion.Inverse(Quaternion.LookRotation(one, restWay));
        second.rotation = Quaternion.LookRotation(end - elbow, out1) * Quaternion.Inverse(Quaternion.LookRotation(two, restWay));
    }

    // Where is his right hand now? We need it for the medal.
    public Vector3 HandSpot(bool right)
    {
        Transform fore = right ? rightHand : leftHand;
        Vector3 rest = ElbowToHand; rest.x *= right ? 1f : -1f;
        return fore.TransformPoint(rest);
    }
}
