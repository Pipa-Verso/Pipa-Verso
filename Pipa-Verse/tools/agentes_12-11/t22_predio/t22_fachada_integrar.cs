// t22 (12/11/2026) — SÓ DEPOIS DO "APROVADO" do Eduardo (Torres_Fachada_APROVAR_2026-11-12.blend) e do exportar_fachadas.py.
// NÃO RODADO. Copiar para tools/ue/rs/ e rodar fora do Play com a trava do Unity, depois de copiar os Torre_Tn_Fachada.fbx para
// Assets/PipaVerse/Environment/Centro/Elevadores/Models/Fachadas/ (Refresh) e passá-los pelo otimiza (regra dos .glb/.fbx novos).
// Por torre (T1,T4,T6,T10,T11,T2,T7), em Bairro_Centro/Elevadores_Torres/Elevador_Tn/SM_Torre_Tn:
//   - APAGA a Janelas_elev (faixas de vidro planas = o "prédio bugado"; substituído = apagado);
//   - instancia Torre_Tn_Fachada.fbx no mesmo Elevador_Tn (mesma origem do SM_Torre_Tn): Tn_Pilastras + Fachada_Tn + Fachada_Tn_LOD1;
//   - LODGroup: LOD0 (perto) = Fachada_Tn + pilastras; LOD1 (longe) = Fachada_Tn_LOD1 + pilastras; some abaixo de 0,6% da tela;
//   - materiais: parede = o mesmo do Corpo_elev da torre; esquadria = a mesma da Janelas_elev antiga; vidro/fundos/granito/ar = URP Lit
//     em Elevadores/Materials/Fachada_*.mat (vidro transparente, suavidade 0,92).
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.Linq; using System.Text; using System.Collections.Generic;
public static class Script {
  const string MOD = "Assets/PipaVerse/Environment/Centro/Elevadores/Models/Fachadas/", MAT = "Assets/PipaVerse/Environment/Centro/Elevadores/Materials/";
  static Material Lit(string nome, Color c, float suave, float metal = 0f, bool transp = false) {
    var p = MAT + nome + ".mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(p); if (m) return m;
    m = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = nome, enableInstancing = true };
    m.SetColor("_BaseColor", c); m.SetFloat("_Smoothness", suave); m.SetFloat("_Metallic", metal);
    if (transp) { m.SetFloat("_Surface", 1); m.SetFloat("_Blend", 0); m.SetOverrideTag("RenderType", "Transparent"); m.renderQueue = 3000;
      m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha); m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha); m.SetFloat("_ZWrite", 0);
      m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); }
    AssetDatabase.CreateAsset(m, p); return m;
  }
  public static string Run() {
    if (EditorApplication.isPlaying) return "ABORTADO: em Play";
    var sb = new StringBuilder();
    var cont = GameObject.Find("ReeloCityBairros/Bairro_Centro/Elevadores_Torres"); if (!cont) return "sem Elevadores_Torres";
    var novos = new Dictionary<string, Material> {
      ["Vidro_fachada"] = Lit("Fachada_Vidro", new Color(0.16f, 0.24f, 0.26f, 0.38f), 0.92f, 0f, true),
      ["Fundo_sala_escura"] = Lit("Fachada_Fundo_Escuro", new Color(0.035f, 0.035f, 0.04f), 0.1f),
      ["Fundo_persiana"] = Lit("Fachada_Fundo_Persiana", new Color(0.58f, 0.55f, 0.49f), 0.3f),
      ["Fundo_cortina"] = Lit("Fachada_Fundo_Cortina", new Color(0.55f, 0.47f, 0.38f), 0.05f),
      ["Peitoril_granito"] = Lit("Fachada_Granito", new Color(0.30f, 0.29f, 0.28f), 0.65f),
      ["Ar_condicionado"] = Lit("Fachada_ArCondicionado", new Color(0.86f, 0.86f, 0.84f), 0.55f),
      ["Ar_condicionado_grade"] = Lit("Fachada_ArCondicionado_Grade", new Color(0.10f, 0.10f, 0.11f), 0.4f, 0.3f) };
    foreach (var T in new[] { "T1", "T4", "T6", "T10", "T11", "T2", "T7" }) {
      var el = cont.transform.Find("Elevador_" + T); if (!el) { sb.AppendLine(T + ": sem Elevador"); continue; }
      var sm = el.Find("SM_Torre_" + T); if (!sm) { sb.AppendLine(T + ": sem SM_Torre"); continue; }
      if (el.Find("Fachada_" + T)) { sb.AppendLine(T + ": já tem fachada"); continue; }
      var corpo = sm.GetComponentsInChildren<MeshRenderer>(true).First(r => r.name.StartsWith("Corpo_elev"));
      var jan = sm.GetComponentsInChildren<MeshRenderer>(true).FirstOrDefault(r => r.name.StartsWith("Janelas_elev"));
      var parede = corpo.sharedMaterials[0]; var esq = jan ? jan.sharedMaterials.FirstOrDefault(m => m && m.name.StartsWith("Esquadria")) : null;
      var fbx = AssetDatabase.LoadAssetAtPath<GameObject>(MOD + "Torre_" + T + "_Fachada.fbx"); if (!fbx) { sb.AppendLine(T + ": sem fbx"); continue; }
      var inst = (GameObject)PrefabUtility.InstantiatePrefab(fbx); inst.name = "Fachada_" + T;
      inst.transform.SetParent(el, false); inst.transform.localPosition = sm.localPosition; inst.transform.localRotation = sm.localRotation; inst.transform.localScale = sm.localScale;
      int camada = corpo.gameObject.layer; var r0 = new List<Renderer>(); var r1 = new List<Renderer>();
      foreach (var r in inst.GetComponentsInChildren<MeshRenderer>(true)) {
        r.gameObject.layer = camada;
        GameObjectUtility.SetStaticEditorFlags(r.gameObject, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic | StaticEditorFlags.ReflectionProbeStatic);
        r.sharedMaterials = r.sharedMaterials.Select(m => m == null ? parede : m.name.StartsWith("Parede_torre") ? parede : m.name.StartsWith("Esquadria") ? (esq ? esq : m)
                                                     : novos.FirstOrDefault(kv => m.name.StartsWith(kv.Key)).Value ?? m).ToArray();
        if (r.name.EndsWith("_LOD1")) r1.Add(r); else if (r.name.StartsWith("Fachada_")) r0.Add(r); else { r0.Add(r); r1.Add(r); }   // pilastras nos dois
      }
      var lg = inst.AddComponent<LODGroup>();
      lg.SetLODs(new[] { new LOD(0.30f, r0.ToArray()), new LOD(0.006f, r1.ToArray()) }); lg.RecalculateBounds();
      if (jan) {   // filho de instância do fbx: desempacota o SM_Torre (só ele) e apaga a peça substituída
        if (PrefabUtility.IsPartOfPrefabInstance(jan.gameObject)) PrefabUtility.UnpackPrefabInstance(PrefabUtility.GetOutermostPrefabInstanceRoot(jan.gameObject), PrefabUnpackMode.OutermostRoot, InteractionMode.AutomatedAction);
        Object.DestroyImmediate(jan.gameObject); }
      sb.AppendLine($"{T}: fachada real ({r0.Count} LOD0 / {r1.Count} LOD1), Janelas_elev apagada");
    }
    var cena = cont.scene; EditorSceneManager.MarkSceneDirty(cena); EditorSceneManager.SaveScene(cena);
    return sb.ToString();
  }
}
