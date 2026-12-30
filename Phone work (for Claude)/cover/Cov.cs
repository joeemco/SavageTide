using UnityEngine; using UnityEditor; using UnityEngine.Rendering; using UnityEngine.Rendering.Universal; using System.IO; using System.Linq;
public static class Cov {
 // Lofi on his bike, without a background. side/up/far = where the camera stands, view = zoom
 public static string Go(string file, float side, float camUp, float far, float lookUp, float view, float lean, float roll) {
  const int S = 1024; var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene(); bool before = scene.isDirty;
  var menu = Object.FindAnyObjectByType<MainMenu>(FindObjectsInactive.Include); var info = GameData.Racers[0];
  var root = new GameObject("cover") { hideFlags = HideFlags.HideAndDontSave }; root.transform.position = new Vector3(0, -700, 0);
  var bike = new GameObject("bike").transform; bike.SetParent(root.transform, false);
  YetiRider yeti; RaceManager.MakeVehicle(bike, info.shape, info.paint, info.paint2, info.fur, out yeti, menu.vehiclePaint, menu.yetiPrefab, 14);
  yeti.pose = Pose.Ride; yeti.lean = lean; yeti.tuck = 0.2f; bike.localRotation = Quaternion.Euler(-9f, 0, roll);
  yeti.Move(.01f); Vector3 at = yeti.head.position + bike.forward * 0.3f + Vector3.up * lookUp, eye = at + Quaternion.Euler(0, side, 0) * Vector3.forward * far + Vector3.up * camUp;
  yeti.head.rotation = Quaternion.Slerp(yeti.head.rotation, Quaternion.LookRotation(eye - yeti.head.position) , 0.75f);
  bool fog = RenderSettings.fog; var am = RenderSettings.ambientMode; var ac = RenderSettings.ambientLight; RenderSettings.fog = false; RenderSettings.ambientMode = AmbientMode.Flat; RenderSettings.ambientLight = new Color(.55f, .62f, .76f);
  var ls = Object.FindObjectsByType<Light>(FindObjectsInactive.Exclude).Where(l => l.enabled).ToArray(); foreach (var l in ls) l.enabled = false;
  var sun = new GameObject("s").AddComponent<Light>(); sun.transform.SetParent(root.transform); sun.type = LightType.Directional; sun.transform.rotation = Quaternion.LookRotation(at - eye) * Quaternion.Euler(24, 32, 0); sun.intensity = 1.25f; sun.color = new Color(1f, .96f, .88f);
  var cam = new GameObject("c").AddComponent<Camera>(); cam.transform.SetParent(root.transform); cam.fieldOfView = view; cam.aspect = 1; cam.transform.position = eye; cam.transform.LookAt(at); cam.nearClipPlane = .05f; cam.farClipPlane = 40; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0, 0, 0, 0); cam.allowHDR = false; cam.gameObject.AddComponent<UniversalAdditionalCameraData>().renderPostProcessing = false;
  var rt = new RenderTexture(S * 2, S * 2, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 }; cam.targetTexture = rt; cam.Render(); cam.Render(); RenderTexture.active = rt; var pic = new Texture2D(S * 2, S * 2, TextureFormat.RGBA32, false); pic.ReadPixels(new Rect(0, 0, S * 2, S * 2), 0, 0); pic.Apply(); RenderTexture.active = null; File.WriteAllBytes(file, pic.EncodeToPNG());
  var h = cam.WorldToViewportPoint(yeti.head.position);
  cam.targetTexture = null; Object.DestroyImmediate(rt); Object.DestroyImmediate(pic); Object.DestroyImmediate(root); foreach (var l in ls) l.enabled = true; RenderSettings.fog = fog; RenderSettings.ambientMode = am; RenderSettings.ambientLight = ac;
  return "ok head " + h + " dirty before " + before + " after " + scene.isDirty; } }
