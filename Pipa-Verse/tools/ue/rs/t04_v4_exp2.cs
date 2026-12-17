// T04 v4: exploração SÓ LEITURA (não grava cena). Fotos em modo de edição de cada categoria de painel sem colisão + dados.
using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic;
public static class Script {
  static string P(Transform t) { var s = t.name; while (t.parent) { t = t.parent; s = t.name + "/" + s; } return s; }
  public static string Run() {
    if (EditorApplication.isPlaying || EditorApplication.isCompiling) return "ABORTADO: play/compilando";
    var dir = "D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T04_muros/v4_exp/"; System.IO.Directory.CreateDirectory(dir);
    var sb = new System.Text.StringBuilder(); Physics.SyncTransforms();
    // campinho
    foreach (var n in new[] { "Trave_1", "Trave_2", "Muro_Campinho" }) { var g = GameObject.Find(n); if (!g) { sb.AppendLine(n + " não achado"); continue; } var r = g.GetComponent<Renderer>(); sb.AppendLine($"{n}: {P(g.transform)} bounds {r?.bounds.min:F2}..{r?.bounds.max:F2}"); }
    foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None)) { if (!r.name.ToLowerInvariant().Contains("grama")) continue; var b = r.bounds; if (b.Contains(new Vector3(37, b.center.y, 8)) && b.size.x < 80 && b.size.z < 80) sb.AppendLine($"grama campinho {P(r.transform)} {b.min:F2}..{b.max:F2}"); }
    foreach (var s in Object.FindObjectsByType<Unity.AI.Navigation.NavMeshSurface>(FindObjectsSortMode.None)) {
      var bs = s.GetBuildSettings(); sb.AppendLine($"surface {s.name} collect={s.collectObjects} geom={s.useGeometry} mask={s.layerMask.value} area={s.defaultArea} centro={s.center} tam={s.size} pos={s.transform.position} voxel={bs.voxelSize} tile={bs.tileSize} agent={bs.agentTypeID} r={bs.agentRadius} h={bs.agentHeight} climb={bs.agentClimb} slope={bs.agentSlope} data={(s.navMeshData ? AssetDatabase.GetAssetPath(s.navMeshData) : "-")} mods={Object.FindObjectsByType<Unity.AI.Navigation.NavMeshModifier>(FindObjectsSortMode.None).Length}/{Object.FindObjectsByType<Unity.AI.Navigation.NavMeshModifierVolume>(FindObjectsSortMode.None).Length}"); }
    // categorias
    var vistas = new List<(string nome, Vector3 c, Vector3 n, float d)>();
    foreach (var (nm, ce, n) in new (string, Vector3, Vector3)[] {
      ("FerForge_Praca", new Vector3(931.64f, 1.91f, 121.31f), new Vector3(0, 0, 1)), ("FerroGrade_LN", new Vector3(-43.32f, 2.82f, 253.42f), new Vector3(1, 0, 0.07f)),
      ("Madeira_LN", new Vector3(-36.77f, 8.55f, 249.32f), new Vector3(1, 0, 0)), ("Canteiro_palma", new Vector3(300.12f, 3.40f, 10.14f), new Vector3(0, 0, -1)),
      ("Hall_painel", new Vector3(770f, 2.06f, 123.13f), new Vector3(0, 0, 1)), ("Barbearia_int", new Vector3(38.65f, 1.38f, 51.30f), new Vector3(0, 0, 1)),
      ("ReeloWear_int", new Vector3(14.00f, 1.30f, 51.20f), new Vector3(0, 0, 1)), ("Subestacao_base", new Vector3(836.0f, 1.05f, 617.0f), new Vector3(-1, 0, 0)) }) {
      vistas.Add((nm + "_a", ce, n, 3f)); vistas.Add((nm + "_b", ce, -n, 3f)); vistas.Add((nm + "_alto", ce, n + Vector3.up * 1.2f, 9f)); vistas.Add((nm + "_altob", ce, -n + Vector3.up * 1.2f, 9f)); }
    var go = new GameObject("t04_cam_tmp"); go.hideFlags = HideFlags.HideAndDontSave; var c = go.AddComponent<Camera>(); c.fieldOfView = 60; c.nearClipPlane = 0.05f; c.farClipPlane = 600;
    try {
      foreach (var (nome, ce, n, d) in vistas) {
        var nn = n.normalized; go.transform.position = ce + nn * d; go.transform.LookAt(ce);
        var rt = RenderTexture.GetTemporary(1280, 720, 24); c.targetTexture = rt; c.Render(); RenderTexture.active = rt;
        var t = new Texture2D(1280, 720, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); t.Apply();
        System.IO.File.WriteAllBytes(dir + nome + ".png", t.EncodeToPNG()); RenderTexture.active = null; c.targetTexture = null; RenderTexture.ReleaseTemporary(rt); Object.DestroyImmediate(t);
        var perto = Physics.OverlapSphere(ce, 1.5f, ~0, QueryTriggerInteraction.Collide).Select(k => P(k.transform) + "[" + k.GetType().Name + (k.isTrigger ? ",trigger" : "") + "]").Distinct().Take(8);
        sb.AppendLine($"{nome}: colisores a 1,5 m: {string.Join(" ; ", perto)}");
      }
    } finally { Object.DestroyImmediate(go); }
    // dados das malhas
    System.Action<string> Info = (pref) => {
      var mfs = Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None).Where(m => m.name.Contains(pref)).ToList();
      var ex = mfs.FirstOrDefault(); if (!ex) { sb.AppendLine(pref + ": nenhum"); return; }
      var r = ex.GetComponent<Renderer>(); var mm = ex.sharedMesh;
      sb.AppendLine($"{pref}: {mfs.Count} objetos; ex {P(ex.transform)} malha={mm.name} v={mm.vertexCount} t={mm.triangles.Length / 3} bounds={r.bounds.size:F2} esc={ex.transform.lossyScale:F2} mats={string.Join(",", r.sharedMaterials.Select(x => x ? x.name + "(" + x.shader.name + ",rq" + x.renderQueue + ",cut=" + (x.HasProperty("_AlphaClip") ? x.GetFloat("_AlphaClip") : -1) + ")" : "-"))} colisores no próprio={ex.GetComponents<Collider>().Length} no pai={ex.transform.parent.GetComponentsInChildren<Collider>().Length} static={ex.gameObject.isStatic} layer={ex.gameObject.layer} lod={ex.GetComponentInParent<LODGroup>() != null}");
      sb.AppendLine("   nomes distintos: " + string.Join(", ", mfs.Select(m => m.name).Distinct().Take(10)) + " | malhas distintas: " + mfs.Select(m => m.sharedMesh).Distinct().Count());
    };
    foreach (var p in new[] { "Fer_forg", "CF_Ferro_grade", "CF_Madeira", "CF_Fibrocimento", "Canteiro_palma", "Painel_Exposicao_Fundo", "SM_Interior_Estrutura", "SM_Facade_" }) Info(p);
    return sb.ToString();
  }
}
