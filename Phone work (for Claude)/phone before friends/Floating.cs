using UnityEngine;

// Everything with this script swims on the waves. Coins also turn around.
public class Floating : MonoBehaviour
{
    public float rough = 1f;
    public float high = 0f;
    public float turning = 0f; // degrees in one second

    float turned;
    Renderer picture;

    void OnEnable() { turned = transform.position.x * 13f; picture = GetComponentInChildren<Renderer>(); }

    void Update()
    {
        Vector3 spot = transform.position;
        float x = spot.x - Phone.Eye.x, z = spot.z - Phone.Eye.z;
        float far = x * x + z * z, most = 200f;
        if (Phone.Light && picture != null) picture.enabled = far < most * most; // a phone does not draw the very small ones far away
        if (far > most * most) return; // too far away, nobody sees it swim
        spot.y = Waves.Height(spot.x, spot.z, rough) + high;
        transform.position = spot;
        if (turning == 0f) return;
        turned += turning * Time.deltaTime;
        transform.rotation = Quaternion.Euler(0f, turned, 0f);
    }
}
