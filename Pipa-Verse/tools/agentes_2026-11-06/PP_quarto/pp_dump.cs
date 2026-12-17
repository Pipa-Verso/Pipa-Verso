// PP (06/11/2026): leitura pura da ReeloCity aberta no editor — raízes, interiores do prólogo, Jogo, Jogador, câmera, volumes, luz
using System.Linq; using System.Text; using UnityEngine; using UnityEditor; using UnityEngine.SceneManagement;
public static class Script {
  static string Comps(GameObject g) => string.Join(",", g.GetComponents<Component>().Where(c=>c!=null).Select(c=>c.GetType().Name));
  public static string Run() {
    var sb = new StringBuilder();
    for (int i=0;i<SceneManager.sceneCount;i++){ var s=SceneManager.GetSceneAt(i); sb.AppendLine($"cena {s.name} carregada={s.isLoaded} raizes={s.rootCount} path={s.path}"); }
    var c = SceneManager.GetSceneByName("ReeloCity");
    foreach (var r in c.GetRootGameObjects()) {
      int n = r.GetComponentsInChildren<Transform>(true).Length;
      sb.AppendLine($"RAIZ {r.name} ativo={r.activeSelf} filhos={n} comps={Comps(r)}");
    }
    var it = c.GetRootGameObjects().FirstOrDefault(g=>g.name=="Interiores");
    if (it!=null) foreach (Transform s in it.transform) {
      var rs = s.GetComponentsInChildren<Renderer>(true); var ls = s.GetComponentsInChildren<Light>(true); var au=s.GetComponentsInChildren<AudioSource>(true);
      var tipos = string.Join(",", s.GetComponentsInChildren<Component>(true).Where(x=>x!=null).Select(x=>x.GetType().Name).Distinct());
      sb.AppendLine($"SALA {s.name} ativo={s.gameObject.activeSelf} pos={s.position} rot={s.eulerAngles} esc={s.lossyScale} renderers={rs.Length} luzes={ls.Length} audio={au.Length} prefab={PrefabUtility.IsPartOfAnyPrefab(s.gameObject)} tipos={tipos}");
      if (s.name.Contains("prologo")) { foreach (Transform f in s) sb.AppendLine($"   - {f.name} ativo={f.gameObject.activeSelf} comps={Comps(f.gameObject)} filhos={f.childCount}"); foreach (var l in ls) sb.AppendLine($"   LUZ {l.name} {l.type} int={l.intensity} range={l.range} sombras={l.shadows} modo={l.lightmapBakeType}"); }
    }
    foreach (var nome in new[]{"Jogo","Jogador","Main Camera","Digo"}) {
      var g = GameObject.Find(nome); if (g==null) { sb.AppendLine($"OBJ {nome} = null"); continue; }
      sb.AppendLine($"OBJ {nome} raiz={g.transform.root.name} cena={g.scene.name} ativo={g.activeInHierarchy} pos={g.transform.position} comps={Comps(g)} filhos={g.transform.childCount} tag={g.tag} layer={g.layer}");
    }
    var cam = Camera.main; if (cam!=null) sb.AppendLine($"Camera.main={cam.name} raiz={cam.transform.root.name} comps={Comps(cam.gameObject)}");
    foreach (var mb in Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None)) {
      if (mb==null || mb.GetType().Name!="Jogo") continue;
      sb.AppendLine($"JOGO em {mb.gameObject.name} (raiz {mb.transform.root.name}) comps={Comps(mb.gameObject)}");
      var so = new SerializedObject(mb); var p = so.GetIterator(); p.NextVisible(true);
      do { if (p.isArray && p.propertyType!=SerializedPropertyType.String) sb.AppendLine($"   {p.name}[{p.arraySize}]"); else if (p.propertyType==SerializedPropertyType.ObjectReference) sb.AppendLine($"   {p.name}={(p.objectReferenceValue? AssetDatabase.GetAssetPath(p.objectReferenceValue):"null")}"); else sb.AppendLine($"   {p.name}"); } while (p.NextVisible(false));
    }
    foreach (var v in Object.FindObjectsByType<UnityEngine.Rendering.Volume>(FindObjectsInactive.Include, FindObjectsSortMode.None))
      sb.AppendLine($"VOLUME {v.name} raiz={v.transform.root.name} global={v.isGlobal} prio={v.priority} perfil={(v.sharedProfile?AssetDatabase.GetAssetPath(v.sharedProfile)+":"+v.sharedProfile.name:"null")} comps={Comps(v.gameObject)}");
    foreach (var l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None)) if (l.type==LightType.Directional) sb.AppendLine($"DIRECIONAL {l.name} raiz={l.transform.root.name} ativo={l.isActiveAndEnabled} int={l.intensity} cor={l.color}");
    sb.AppendLine($"RENDER fog={RenderSettings.fog} modo={RenderSettings.fogMode} cor={RenderSettings.fogColor} dens={RenderSettings.fogDensity} ini={RenderSettings.fogStartDistance} fim={RenderSettings.fogEndDistance} sky={(RenderSettings.skybox?RenderSettings.skybox.name+" "+AssetDatabase.GetAssetPath(RenderSettings.skybox):"null")} sol={(RenderSettings.sun?RenderSettings.sun.name:"null")} amb={RenderSettings.ambientMode} ambInt={RenderSettings.ambientIntensity} refl={RenderSettings.defaultReflectionMode} reflInt={RenderSettings.reflectionIntensity} reflRes={RenderSettings.defaultReflectionResolution} bounces={RenderSettings.reflectionBounces}");
    sb.AppendLine($"LIGHTMAPS n={LightmapSettings.lightmaps.Length} probes={(LightmapSettings.lightProbes!=null?LightmapSettings.lightProbes.count:0)} lightingSettings={(Lightmapping.TryGetLightingSettings(out var ls0)? AssetDatabase.GetAssetPath(ls0):"null")} lightingData={(Lightmapping.lightingDataAsset?AssetDatabase.GetAssetPath(Lightmapping.lightingDataAsset):"null")}");
    var es = Object.FindObjectsByType<UnityEngine.EventSystems.EventSystem>(FindObjectsInactive.Include, FindObjectsSortMode.None); sb.AppendLine("EventSystems=" + es.Length + " " + string.Join(",", es.Select(e=>e.transform.root.name)));
    var rp = Object.FindObjectsByType<ReflectionProbe>(FindObjectsInactive.Include, FindObjectsSortMode.None); sb.AppendLine("ReflectionProbes=" + rp.Length + " " + string.Join(",", rp.Take(10).Select(e=>e.name+"@"+e.transform.root.name)));
    var ad = Object.FindObjectsByType<AudioListener>(FindObjectsInactive.Include, FindObjectsSortMode.None); sb.AppendLine("AudioListeners=" + string.Join(",", ad.Select(e=>e.name)));
    System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-06/PP_quarto/dump_cidade.txt", sb.ToString());
    return "ok " + sb.Length;
  }
}
