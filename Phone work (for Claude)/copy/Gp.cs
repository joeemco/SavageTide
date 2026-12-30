using System; using System.Linq; using UnityEngine; using UnityEngine.Rendering.Universal; using Unity.Profiling; using Object=UnityEngine.Object; using Task=System.Threading.Tasks.Task;
public static class Gp {
 static UniversalRenderPipelineAsset U=>(UniversalRenderPipelineAsset)UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline;
 static ProfilerRecorder g;
 static async System.Threading.Tasks.Task<float> One(int ms){ await Task.Delay(180); g=ProfilerRecorder.StartNew(ProfilerCategory.Render,"GPU Frame Time",400); await Task.Delay(ms); var l=Enumerable.Range(0,g.Count).Select(i=>g.GetSample(i).Value/1e6f).Where(x=>x>0).OrderBy(x=>x).ToArray(); g.Dispose(); return l.Length==0?-1:l[l.Length/2]; }
 static void Set(string part,bool on){ foreach(var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include)) if(part=="drops"?r is ParticleSystemRenderer:r.sharedMaterial&&!(r is ParticleSystemRenderer)&&r.sharedMaterial.name.StartsWith(part)) r.enabled=on; }
 public static async System.Threading.Tasks.Task<string> Go(float at,float scale){ var h=Object.FindAnyObjectByType<Phone>(); h.enabled=false; Application.targetFrameRate=60; var m=Object.FindAnyObjectByType<RaceManager>(); if(at>0){ var b=m.You; b.PutAt(m.route,m.map,at,0); b.velocity=m.route.Ahead(at)*30; b.speed=30; for(int i=1;i<7;i++){ m.bikes[i].PutAt(m.route,m.map,at+4+i*4,(i%3-1)*5); m.bikes[i].speed=28; m.bikes[i].velocity=m.route.Ahead(at)*28; } m.chase.Jump(); await Task.Delay(1500);} 
  Time.timeScale=0; U.renderScale=scale; if(U.shadowDistance<1) U.shadowDistance=70; Shader.EnableKeyword("YETI_LIGHT"); var c=Camera.main.GetComponent<UniversalAdditionalCameraData>(); int aa=U.msaaSampleCount;
  string s="at "+m.You.distance.ToString("0")+" "+m.route.places[m.route.PlaceNumber(m.You.distance)].kind+" aa"+aa+" GPU ms: all "+(await One(900)).ToString("0.0");
  async Task T(string n,Action<bool> d){ d(false); s+=" | no "+n+" "+(await One(700)).ToString("0.0"); d(true); }
  await T("easy paint",b=>{ if(b) Shader.EnableKeyword("YETI_LIGHT"); else Shader.DisableKeyword("YETI_LIGHT"); });
  float sh=U.shadowDistance; await T("shadow",b=>U.shadowDistance=b?sh:0); await T("post",b=>c.renderPostProcessing=b); await T("msaa",b=>U.msaaSampleCount=b?aa:1); await T("hdr",b=>U.supportsHDR=b);
  foreach(var p in new[]{"drops","Water","Land","Things","Leaves","Yeti","Vehicle","Foam","Sky"}) await T(p,b=>Set(p,b));
  await T("ui",b=>{ foreach(var k in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include)) if(k.isRootCanvas) k.enabled=b; });
  s+=" | all again "+(await One(700)).ToString("0.0"); Time.timeScale=1; h.enabled=true; return s; }
}
