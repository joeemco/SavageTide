using UnityEngine;

// Everything with this script swims on the waves. Coins also turn around.
public class Floating : MonoBehaviour
{
    public float rough = 1f;
    public float high = 0f;
    public float turning = 0f; // degrees in one second

    float turned;

    void OnEnable() { turned = transform.position.x * 13f; }

    void Update()
    {
        Vector3 spot = transform.position;
        spot.y = Waves.Height(spot.x, spot.z, rough) + high;
        transform.position = spot;
        if (turning == 0f) return;
        turned += turning * Time.deltaTime;
        transform.rotation = Quaternion.Euler(0f, turned, 0f);
    }
}
