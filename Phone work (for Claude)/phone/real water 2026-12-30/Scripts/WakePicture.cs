using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// Real waves behind the vehicles! We have a small picture of the water from above. Every vehicle pushes the water down in it,
// and the shader Wake.shader lets the waves run, meet and fade away. The water shader reads this picture.
[DefaultExecutionOrder(1100)] // all the vehicles must move first
public class WakePicture : MonoBehaviour
{
    const float Size = 104f;      // so many metres of water are in the picture
    const float Step = 1f / 60f;  // the waves move 60 times in one second
    const int Most = 24;

    struct Hull { public Vector4 line, much; }
    static readonly List<Hull> hulls = new List<Hull>();

    readonly RenderTexture[] pictures = new RenderTexture[2];
    readonly Vector4[] lines = new Vector4[Most], muches = new Vector4[Most];
    Material paint;
    CommandBuffer work;
    int turn, dots;
    float time;
    Vector2 corner;

    // A hull went from one spot to another. push = how hard, foam = how white, wide = in metres, shadow = how dark is it under it.
    public static void Push(Vector3 from, Vector3 to, float push, float foam, float wide, float shadow)
    {
        if (!Looks.Wakes || hulls.Count > 200) return;
        if ((from - to).sqrMagnitude > 36f) from = to; // it jumped to another place
        hulls.Add(new Hull { line = new Vector4(from.x, from.z, to.x, to.z), much = new Vector4(push, foam, wide, shadow) });
    }

    void Make(int many)
    {
        dots = many;
        for (int i = 0; i < 2; i++)
        {
            if (pictures[i] != null) { pictures[i].Release(); Destroy(pictures[i]); }
            pictures[i] = new RenderTexture(dots, dots, 0, RenderTextureFormat.ARGBHalf, RenderTextureReadWrite.Linear) { name = "Wake " + i, filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            pictures[i].Create();
            RenderTexture old = RenderTexture.active; RenderTexture.active = pictures[i]; GL.Clear(false, true, Color.clear); RenderTexture.active = old;
        }
        corner = new Vector2(-1e6f, -1e6f);
    }

    void OnDestroy()
    {
        for (int i = 0; i < 2; i++) if (pictures[i] != null) pictures[i].Release();
        if (work != null) work.Release();
        hulls.Clear();
    }

    void LateUpdate()
    {
        Camera eye = Camera.main;
        if (!Looks.Wakes || eye == null) { hulls.Clear(); return; }
        if (paint == null) { paint = Resources.Load<Material>("Wake"); work = new CommandBuffer { name = "Wakes" }; if (paint == null) { enabled = false; return; } }
        int want = Looks.Level == 1 ? 256 : Looks.Level == 2 ? 512 : 768;
        if (dots != want || !pictures[0].IsCreated()) Make(want);
        time = Mathf.Min(time + Time.deltaTime, Step * 3f);
        if (time < Step) return;

        // The picture moves with the camera. It lies mostly in front of you.
        float dot = Size / dots;
        Vector3 flat = eye.transform.forward; flat.y = 0f; flat.Normalize();
        Vector3 middle = eye.transform.position + flat * (Size * 0.34f);
        Vector2 now = new Vector2(Mathf.Floor((middle.x - Size * 0.5f) / dot) * dot, Mathf.Floor((middle.z - Size * 0.5f) / dot) * dot);
        Vector2 moved = new Vector2(Mathf.Round((now.x - corner.x) / dot), Mathf.Round((now.y - corner.y) / dot));
        moved = Vector2.Max(Vector2.Min(moved, Vector2.one * dots * 2f), Vector2.one * -dots * 2f);
        corner = now;

        // Only the vehicles close to the picture count.
        int many = 0;
        for (int i = 0; i < hulls.Count && many < Most; i++)
        {
            Vector4 line = hulls[i].line;
            if (line.z < now.x || line.w < now.y || line.z > now.x + Size || line.w > now.y + Size) continue;
            lines[many] = line; muches[many] = hulls[i].much; many++;
        }
        hulls.Clear();

        Vector4 area = new Vector4(now.x, now.y, Size, 1f / Size);
        paint.SetVectorArray("_Hull", lines); paint.SetVectorArray("_HullMuch", muches); paint.SetFloat("_HullCount", many);
        Shader.SetGlobalVector("_WakeArea", area);
        Shader.SetGlobalVector("_WakeDot", new Vector4(1f / dots, dot, 0f, 0f));
        // The waves must run equally fast (6 metres in one second), also in a picture with fewer dots.
        float run = Mathf.Min(0.48f, 6f * Step / dot * (6f * Step / dot));
        work.Clear();
        while (time >= Step)
        {
            time -= Step;
            MaterialPropertyBlock block = new MaterialPropertyBlock();
            block.SetTexture("_Old", pictures[turn]);
            block.SetVector("_Step", new Vector4(run, 0.985f, 0.9900f, dots));
            block.SetVector("_Moved", moved);
            turn = 1 - turn;
            work.SetRenderTarget(pictures[turn]);
            work.DrawProcedural(Matrix4x4.identity, paint, 0, MeshTopology.Triangles, 3, 1, block);
            moved = Vector2.zero;
        }
        Graphics.ExecuteCommandBuffer(work);
        Shader.SetGlobalTexture("_WakePic", pictures[turn]);
    }
}
