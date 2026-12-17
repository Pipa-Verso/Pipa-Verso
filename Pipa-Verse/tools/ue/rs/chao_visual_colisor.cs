// 26/11/2026: SÓ LEITURA — diferença de altura entre o chão DESENHADO e o colisor dele, em volta de galinhas, gatos, jogador e NPCs.
// Para cada bicho/pessoa: raio de cima para baixo no colisor (Physics) e no mesmo ponto a malha desenhada (MeshRenderer com o nome do
// colisor sem "_colisor", ou qualquer malha de chão legível sob o ponto). Mede em mm (desenhado − colisor). Não altera nada.
using UnityEngine; using System.Text; using System.Linq; using System.Collections.Generic;
public static class Script { public static string Run() {
  var s = new StringBuilder(); var alvos = new List<Transform>();
  foreach (var t in Object.FindObjectsOfType<Transform>()) { var n = t.name; if (t.parent == null) continue;
    if (n.StartsWith("Galinha_") || n.StartsWith("Gato_") || n == "AvatarJogador" && t.root.name.Contains("Jogador") || n.StartsWith("Morador da cidade") || n.StartsWith("Empinador_")) alvos.Add(t); }
  int k = 0; var por = new Dictionary<string, List<float>>();
  foreach (var t in alvos.Take(80)) {
    var o = t.position + Vector3.up * 1.5f;
    if (!Physics.Raycast(o, Vector3.down, out var h, 4f, ~0, QueryTriggerInteraction.Ignore)) continue;
    string nome = h.collider.name; string vis = nome.EndsWith("_colisor") ? nome.Substring(0, nome.Length - 8) : nome;
    var go = GameObject.Find(vis); var mf = go != null ? go.GetComponent<MeshFilter>() : null;
    if (mf == null || mf.sharedMesh == null || !mf.sharedMesh.isReadable) { var mc = h.collider as MeshCollider; continue; }
    // altura da malha desenhada no ponto: triângulo sob o ponto (busca simples)
    var m = mf.sharedMesh; var v = m.vertices; var tri = m.triangles; var L = mf.transform.localToWorldMatrix; float melhor = float.NaN;
    var p = new Vector2(h.point.x, h.point.z);
    for (int i = 0; i < tri.Length; i += 3) { Vector3 a = L.MultiplyPoint3x4(v[tri[i]]), b = L.MultiplyPoint3x4(v[tri[i + 1]]), c = L.MultiplyPoint3x4(v[tri[i + 2]]);
      float d = (b.z - c.z) * (a.x - c.x) + (c.x - b.x) * (a.z - c.z); if (Mathf.Abs(d) < 1e-9f) continue;
      float l1 = ((b.z - c.z) * (p.x - c.x) + (c.x - b.x) * (p.y - c.z)) / d, l2 = ((c.z - a.z) * (p.x - c.x) + (a.x - c.x) * (p.y - c.z)) / d, l3 = 1 - l1 - l2;
      if (l1 < 0 || l2 < 0 || l3 < 0) continue; float y = l1 * a.y + l2 * b.y + l3 * c.y; if (float.IsNaN(melhor) || Mathf.Abs(y - h.point.y) < Mathf.Abs(melhor - h.point.y)) melhor = y; }
    if (float.IsNaN(melhor)) continue;
    float mm = (melhor - h.point.y) * 1000f; string chave = nome; if (!por.ContainsKey(chave)) por[chave] = new List<float>(); por[chave].Add(mm);
    if (k++ < 30) s.Append($"{t.name} sobre {nome}: desenhado − colisor = {mm:F1} mm\n");
  }
  s.Append("POR CHÃO (colisor): "); foreach (var kv in por) s.Append($"{kv.Key}: {kv.Value.Min():F1}…{kv.Value.Max():F1} mm ({kv.Value.Count}) | ");
  return k == 0 ? "nenhum ponto medido (malha desenhada não legível ou sem alvos)" : s.ToString(); } }
