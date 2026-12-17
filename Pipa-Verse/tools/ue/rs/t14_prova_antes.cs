using UnityEngine; using UnityEditor; using System.Linq; using System.Text; using System.Collections.Generic;
// T14 prova em MODO DE EDIÇÃO: a cápsula do jogador (igual ao Jogador.Configurar) vem a 11 m/s (bike) e bate no mesmo ponto
// onde ficava presa; depois tenta sair para trás e para os lados. Foto: vermelho = onde bateu, verde = onde conseguiu ir.
public static class Script {
  const string PASTA = "D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T14_preso_predios/";
  // ANTES: desfaz em MEMÓRIA as correções do T14 (sem salvar), fotografa, e restaura no finally
  public static string Run() {
    var convexos = new List<MeshCollider>(); var malhas = new List<(MeshCollider, Mesh)>(); var arv = new List<(Transform, Vector3)>();
    try {
      foreach (var l in System.IO.File.ReadAllLines(PASTA + "antes/colisores_convertidos.txt")) { var p = l.Split((char)9); var g = GameObject.Find(p[0]); if (!g) continue; var mc = g.GetComponents<MeshCollider>().ElementAtOrDefault(int.Parse(p[1])); if (mc && mc.convex) { mc.convex = false; convexos.Add(mc); } }
      foreach (var arq in new[] { "chao_trocado_chao_aplicar.txt", "chao_trocado_mural_aplicar.txt" }) foreach (var l in System.IO.File.ReadAllLines(PASTA + "antes/" + arq)) {
        var p = l.Split(new[] { " | " }, System.StringSplitOptions.None); var g = GameObject.Find(p[0]); if (!g) continue; var mc = g.GetComponent<MeshCollider>();
        var orig = AssetDatabase.LoadAllAssetsAtPath(p[1]).OfType<Mesh>().FirstOrDefault(x => x.name == p[2]); if (mc && orig) { malhas.Add((mc, mc.sharedMesh)); mc.sharedMesh = orig; } }
      var ci0 = System.Globalization.CultureInfo.GetCultureInfo("pt-BR");
      foreach (var l in System.IO.File.ReadAllLines(PASTA + "antes/arvores_arvores_aplicar.txt")) { var p = l.Split((char)9); var g = GameObject.Find(p[0]); if (!g) continue; var xyz = p[1].Substring(6).Split(';'); arv.Add((g.transform, g.transform.position)); g.transform.position = new Vector3(float.Parse(xyz[0], ci0), float.Parse(xyz[1], ci0), float.Parse(xyz[2], ci0)); }
      Physics.SyncTransforms();
      return $"desfeito_em_memoria convexos={convexos.Count} malhas={malhas.Count} arvores={arv.Count} || " + Prova();
    } finally {
      foreach (var mc in convexos) mc.convex = true; foreach (var (mc, m) in malhas) mc.sharedMesh = m; foreach (var (t, p) in arv) t.position = p; Physics.SyncTransforms();
    }
  }
  static string Prova() {
  string pref = "antes"; var ci = System.Globalization.CultureInfo.InvariantCulture; int mask = ~((1<<8)|(1<<9)|(1<<10)|(1<<11)|(1<<12));
  var casos = new (string nome, Vector3 bate, float ang, Vector3 cam, Vector3 alvo)[] {
    ("loja_porta_enrolar_Q14_116", new Vector3(503.76f, 0.17f, 316.73f), 120f, new Vector3(507.5f, 2.6f, 312.5f), new Vector3(503.0f, 1.2f, 317.0f)),
    ("loja_Q4_036",                new Vector3(382.20f, 0.17f, 228.24f), 240f, new Vector3(378.0f, 2.6f, 224.0f), new Vector3(382.5f, 1.2f, 228.3f)),
    ("calcada_parque_Predio_005",  new Vector3(711.24f, -0.06f, 236.61f), 30f, new Vector3(711.3f, 14f, 232.0f), new Vector3(711.24f, 0f, 236.61f)),
    ("arena_mural",                new Vector3(374.70f, 3.19f, 85.46f), 150f, new Vector3(371.0f, 9.0f, 79.0f), new Vector3(372.0f, 3.5f, 86.5f)),
    ("palmeira_Q10_103",           new Vector3(421.19f, 0.17f, 349.24f), 150f, new Vector3(425.0f, 2.5f, 345.0f), new Vector3(421.2f, 1.0f, 349.2f)) };
  var go = new GameObject("t14_cc_tmp"); go.hideFlags = HideFlags.HideAndDontSave; go.layer = 9;
  var cc = go.AddComponent<CharacterController>(); cc.radius = 0.32f; cc.height = 1.84f; cc.center = new Vector3(0, 0.92f, 0); cc.stepOffset = 0.2f; cc.slopeLimit = 50; cc.skinWidth = 0.02f; cc.minMoveDistance = 0;
  var camgo = new GameObject("t14_cam_tmp"); camgo.hideFlags = HideFlags.HideAndDontSave; var cam = camgo.AddComponent<Camera>(); cam.fieldOfView = 60; cam.nearClipPlane = 0.05f; cam.farClipPlane = 400;
  var sb = new StringBuilder();
  foreach (var cs in casos) {
    var d = new Vector3(Mathf.Sin(cs.ang * Mathf.Deg2Rad), 0, Mathf.Cos(cs.ang * Mathf.Deg2Rad));
    var ini = cs.bate + d * 3.5f; if (Physics.Raycast(new Vector3(ini.x, cs.bate.y + 2.5f, ini.z), Vector3.down, out var hc, 6f, mask, QueryTriggerInteraction.Ignore)) ini.y = hc.point.y + 0.03f;
    go.transform.position = ini; Physics.SyncTransforms();
    CollisionFlags f = 0; for (int s = 0; s < 60; s++) f = cc.Move(-d * 0.22f + Vector3.down * 0.35f);
    var bate = go.transform.position;
    var dentro = Physics.OverlapCapsule(bate + Vector3.up * 0.4f, bate + Vector3.up * 1.4f, 0.24f, mask, QueryTriggerInteraction.Ignore).Where(c => c != cc).Select(c => c.name).ToArray();
    float melhor = 0; Vector3 saiu = bate; var lado = Vector3.Cross(Vector3.up, d);
    foreach (var e in new[] { d, lado, -lado }) { go.transform.position = bate; Physics.SyncTransforms(); for (int s = 0; s < 25; s++) cc.Move(e * 0.12f + Vector3.down * 0.35f); var dd = go.transform.position - bate; dd.y = 0; if (dd.magnitude > melhor) { melhor = dd.magnitude; saiu = go.transform.position; } }
    sb.AppendLine($"{pref}_{cs.nome}: inicio=({ini.x:F2};{ini.y:F2};{ini.z:F2}) bateu=({bate.x:F2};{bate.y:F2};{bate.z:F2}) flags={f} dentro_de=[{string.Join(",", dentro)}] saiu={melhor:F2} m {(melhor < 0.25f ? "PRESO" : "LIVRE")}");
    // foto
    var marc = new List<GameObject>();
    foreach (var (p, cor) in new[] { (bate, new Color(1f, 0.15f, 0.1f)), (saiu, new Color(0.1f, 0.85f, 0.2f)) }) {
      var m = GameObject.CreatePrimitive(PrimitiveType.Capsule); m.hideFlags = HideFlags.HideAndDontSave; Object.DestroyImmediate(m.GetComponent<Collider>());
      m.transform.position = p + Vector3.up * 0.92f; m.transform.localScale = new Vector3(0.64f, 0.92f, 0.64f);
      var mat = new Material(Shader.Find("Universal Render Pipeline/Unlit")); mat.color = cor; m.GetComponent<Renderer>().sharedMaterial = mat; marc.Add(m); }
    camgo.transform.position = cs.cam; camgo.transform.LookAt(cs.alvo);
    var rt = RenderTexture.GetTemporary(1600, 900, 24); cam.targetTexture = rt; cam.Render(); RenderTexture.active = rt;
    var tx = new Texture2D(1600, 900, TextureFormat.RGB24, false); tx.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0); tx.Apply();
    System.IO.File.WriteAllBytes($"D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T14_preso_predios/provas/{pref}_{cs.nome}.png", tx.EncodeToPNG());
    RenderTexture.active = null; cam.targetTexture = null; RenderTexture.ReleaseTemporary(rt); Object.DestroyImmediate(tx);
    foreach (var m in marc) Object.DestroyImmediate(m);
  }
  Object.DestroyImmediate(go); Object.DestroyImmediate(camgo);
  System.IO.File.WriteAllText($"D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T14_preso_predios/provas/{pref}_resultado.txt", sb.ToString());
  return sb.ToString().Replace("\n", " | ");
}}
