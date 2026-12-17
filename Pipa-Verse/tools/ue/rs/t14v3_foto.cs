using UnityEngine; using UnityEditor; using System.Linq; using System.Text; using System.Collections.Generic;
// T14 v3 prova em MODO DE EDIÇÃO (nada salvo): a cápsula do jogador entra no vão da porta (a pé 6 m/s ou bike 11 m/s), bate,
// e tenta sair. Foto do mesmo jeito do print do Eduardo (de cima, de frente/direita, à noite opcional) com uma bike do jogo no
// lugar onde a cápsula parou (vermelho = parou/bateu, verde = onde conseguiu ir ao sair). Câmera temporária só em edição.
// ARG: nome;portaX;portaY;portaZ;nX;nZ;ang;passo;noite
public static class Script { public static string Run() {
  var ci = System.Globalization.CultureInfo.InvariantCulture; var a = "@ARG@".Split(';'); string nome = a[0];
  var porta = new Vector3(float.Parse(a[1], ci), float.Parse(a[2], ci), float.Parse(a[3], ci)); var n = new Vector3(float.Parse(a[4], ci), 0, float.Parse(a[5], ci)).normalized;
  float ang = float.Parse(a[6], ci), passo = float.Parse(a[7], ci); bool noite = a[8] == "1"; bool antesV = a.Length > 9 && a[9] == "antes";
  int mask = ~((1<<8)|(1<<9)|(1<<10)|(1<<11)|(1<<12));
  // "antes": só na memória, os colisores de face dupla perto da porta voltam a ser de UMA face (a 1ª metade dos triângulos = a malha
  // original), como era antes de qualquer correção; tudo volta no fim. Nada é salvo.
  var volta = new List<(MeshCollider, Mesh, bool)>();
  if (antesV) foreach (var mc in Physics.OverlapSphere(porta, 12f, mask, QueryTriggerInteraction.Ignore).OfType<MeshCollider>().Distinct()) {
    var sm = mc.sharedMesh; if (!sm || !(sm.name.EndsWith("_T14dupla") || sm.name.StartsWith("colisao_face_dupla"))) continue;
    var t = sm.triangles; var um = new Mesh(); um.indexFormat = sm.indexFormat; um.vertices = sm.vertices; um.triangles = t.Take(t.Length / 2).ToArray();
    volta.Add((mc, sm, mc.convex)); mc.convex = false; mc.sharedMesh = um; }
  Physics.SyncTransforms();
  var go = new GameObject("t14_cc_tmp"); go.hideFlags = HideFlags.HideAndDontSave; go.layer = 9;
  var cc = go.AddComponent<CharacterController>(); cc.radius = 0.32f; cc.height = 1.84f; cc.center = new Vector3(0, 0.92f, 0); cc.stepOffset = 0.2f; cc.slopeLimit = 50; cc.skinWidth = 0.02f; cc.minMoveDistance = 0;
  var m = Quaternion.Euler(0, ang, 0) * (-n); var ini = porta - m * 3f;
  if (Physics.Raycast(new Vector3(ini.x, porta.y + 2.5f, ini.z), Vector3.down, out var hc, 6f, mask, QueryTriggerInteraction.Ignore)) ini.y = hc.point.y + 0.03f;
  go.transform.position = ini; Physics.SyncTransforms(); CollisionFlags f = 0;
  for (int s = 0; s < 80; s++) f = cc.Move(m * passo + Vector3.down * 0.35f);
  var bate = go.transform.position; var lado = Vector3.Cross(Vector3.up, m);
  float melhor = 0; Vector3 saiu = bate; var res = new StringBuilder();
  foreach (var (e, nm) in new[] { (-m, "tras"), (lado, "lado1"), (-lado, "lado2"), ((-m + lado).normalized, "diag1"), ((-m - lado).normalized, "diag2") }) {
    go.transform.position = bate; Physics.SyncTransforms(); for (int s = 0; s < 25; s++) cc.Move(e * 0.12f + Vector3.down * 0.35f);
    var dd = go.transform.position - bate; dd.y = 0; res.Append($"{nm}={dd.magnitude:F2} "); if (dd.magnitude > melhor) { melhor = dd.magnitude; saiu = go.transform.position; } }
  float dentro = Vector3.Dot(bate - porta, -n);
  string txt = $"{nome}: inicio=({ini.x:F2};{ini.y:F2};{ini.z:F2}) {passo * 50f:F0}m/s ang={ang} bateu=({bate.x:F2};{bate.y:F2};{bate.z:F2}) entrou_no_vao={dentro:F2}m flags={f} saida[{res}] melhor={melhor:F2} {(melhor < 0.25f ? "PRESO" : "LIVRE")}";
  // marcadores + uma bike do jogo no ponto onde parou
  var tmp = new List<GameObject>();
  foreach (var (p, cor) in new[] { (bate, new Color(1f, 0.15f, 0.1f)), (saiu, new Color(0.1f, 0.85f, 0.2f)) }) {
    var c = GameObject.CreatePrimitive(PrimitiveType.Capsule); c.hideFlags = HideFlags.HideAndDontSave; Object.DestroyImmediate(c.GetComponent<Collider>());
    c.transform.position = p + Vector3.up * 0.92f; c.transform.localScale = new Vector3(0.64f, 0.92f, 0.64f);
    var mat = new Material(Shader.Find("Universal Render Pipeline/Unlit")); mat.color = cor; c.GetComponent<Renderer>().sharedMaterial = mat; tmp.Add(c); }
  var tb = System.AppDomain.CurrentDomain.GetAssemblies().Select(x => x.GetTypes().FirstOrDefault(t => t.Name == "Bicicleta")).FirstOrDefault(t => t != null);
  if (tb != null) { var bk = Object.FindObjectsByType(tb, FindObjectsInactive.Exclude, FindObjectsSortMode.None).FirstOrDefault() as Component;
    if (bk) { var copia = Object.Instantiate(bk.gameObject); copia.hideFlags = HideFlags.HideAndDontSave; foreach (var col in copia.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(col);
      foreach (var mb in copia.GetComponentsInChildren<MonoBehaviour>()) mb.enabled = false;
      copia.transform.position = new Vector3(bate.x, bate.y - 0.02f, bate.z) + lado * 0.45f; copia.transform.rotation = Quaternion.LookRotation(m); tmp.Add(copia); } }
  // luz da noite (só para a foto; volta no fim)
  var luzes = Object.FindObjectsByType<Light>(FindObjectsSortMode.None).Where(l => l.type == LightType.Directional).ToList();
  var antes = luzes.Select(l => (l.intensity, l.transform.rotation)).ToList(); var amb = RenderSettings.ambientIntensity; var ambC = RenderSettings.ambientLight; var refl = RenderSettings.reflectionIntensity;
  if (noite) { foreach (var l in luzes) l.intensity *= 0.08f; RenderSettings.ambientIntensity = amb * 0.25f; RenderSettings.ambientLight = ambC * 0.25f; RenderSettings.reflectionIntensity = refl * 0.3f; }
  var camgo = new GameObject("t14_cam_tmp"); camgo.hideFlags = HideFlags.HideAndDontSave; var cam = camgo.AddComponent<Camera>(); cam.fieldOfView = 50; cam.nearClipPlane = 0.05f; cam.farClipPlane = 400;
  var tn = Vector3.Cross(Vector3.up, n);
  camgo.transform.position = porta + n * 4.2f + tn * 1.6f + Vector3.up * 4.6f; camgo.transform.LookAt(porta - n * 0.3f + Vector3.up * 0.9f);
  var rt = RenderTexture.GetTemporary(1600, 1130, 24); cam.targetTexture = rt; cam.Render(); RenderTexture.active = rt;
  var tx = new Texture2D(1600, 1130, TextureFormat.RGB24, false); tx.ReadPixels(new Rect(0, 0, 1600, 1130), 0, 0); tx.Apply();
  System.IO.File.WriteAllBytes($"D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T14_preso_predios/provas/v3_{nome}.png", tx.EncodeToPNG());
  RenderTexture.active = null; cam.targetTexture = null; RenderTexture.ReleaseTemporary(rt); Object.DestroyImmediate(tx);
  if (noite) { for (int i = 0; i < luzes.Count; i++) { luzes[i].intensity = antes[i].intensity; luzes[i].transform.rotation = antes[i].rotation; } RenderSettings.ambientIntensity = amb; RenderSettings.ambientLight = ambC; RenderSettings.reflectionIntensity = refl; }
  foreach (var (mc, sm, cv) in volta) { var um = mc.sharedMesh; mc.sharedMesh = sm; mc.convex = cv; Object.DestroyImmediate(um); } Physics.SyncTransforms();
  txt += antesV ? $" [ANTES: {volta.Count} colisores de uma face, só na memória]" : "";
  foreach (var x in tmp) Object.DestroyImmediate(x); Object.DestroyImmediate(go); Object.DestroyImmediate(camgo);
  System.IO.File.AppendAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T14_preso_predios/provas/v3_resultado.txt", txt + "\n");
  return txt;
}}
