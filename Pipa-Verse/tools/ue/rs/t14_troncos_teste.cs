using UnityEngine; using System.Linq; using System.Text; using System.Collections.Generic;
// T14: para cada tronco colado num prédio, a cápsula do jogador passa raspando entre tronco e parede (2 sentidos, 6 e 11 m/s,
// e também mirando o tronco de frente) e tenta sair. Só lê.
public static class Script { public static string Run() {
  int mask = ~((1<<8)|(1<<9)|(1<<10)|(1<<11)|(1<<12)); var sb = new StringBuilder(); int nT = 0, nP = 0, nS = 0;
  var go = new GameObject("t14_cc_tmp"); go.hideFlags = HideFlags.HideAndDontSave; go.layer = 9;
  var cc = go.AddComponent<CharacterController>(); cc.radius = 0.32f; cc.height = 1.84f; cc.center = new Vector3(0, 0.92f, 0); cc.stepOffset = 0.2f; cc.slopeLimit = 50; cc.skinWidth = 0.02f; cc.minMoveDistance = 0;
  var ci = System.Globalization.CultureInfo.InvariantCulture;
  foreach (var l in System.IO.File.ReadAllLines("D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T14_preso_predios/troncos_colados.txt")) {
    var p = l.Split('\t'); var tgo = GameObject.Find(p[0]); if (!tgo) continue; var cap = tgo.GetComponent<CapsuleCollider>(); if (!cap) continue;
    var b = cap.bounds; var c = new Vector3(b.center.x, b.min.y, b.center.z); float r = Mathf.Max(b.extents.x, b.extents.z);
    // direção da parede: raio horizontal mais curto que bate em algo alto
    float melhorD = 9; Vector3 n = Vector3.zero;
    for (int k = 0; k < 24; k++) { var d = Quaternion.Euler(0, k * 15, 0) * Vector3.forward;
      foreach (var h in Physics.RaycastAll(c + Vector3.up * 1.0f + d * (r + 0.01f), d, 1.5f, mask, QueryTriggerInteraction.Ignore)) if (h.collider != cap && h.collider.bounds.size.y > 2f && h.distance < melhorD) { melhorD = h.distance; n = -h.normal; n.y = 0; n.Normalize(); } }
    if (n == Vector3.zero) continue; nT++;
    var t = Vector3.Cross(Vector3.up, n).normalized;
    var fenda = c + n * (r + melhorD * 0.5f);
    var casos = new List<(Vector3 ini, Vector3 dir)>();
    foreach (var s in new[] { 1f, -1f }) { casos.Add((fenda + t * s * 3f, -t * s)); casos.Add((c - n * 2.5f + t * s * 1.5f, (fenda - (c - n * 2.5f + t * s * 1.5f)).normalized)); }
    foreach (var (ini0, dir) in casos) foreach (var passo in new[] { 0.12f, 0.22f }) {
      var ini = ini0; if (!Physics.Raycast(ini + Vector3.up * 2f, Vector3.down, out var hc, 4f, mask, QueryTriggerInteraction.Ignore)) continue; ini.y = hc.point.y + 0.03f;
      if (Physics.CheckCapsule(ini + Vector3.up * 0.34f, ini + Vector3.up * 1.5f, 0.3f, mask, QueryTriggerInteraction.Ignore)) continue;
      nS++; go.transform.position = ini; Physics.SyncTransforms();
      for (int s = 0; s < 40; s++) cc.Move(dir * passo + Vector3.down * 0.35f);
      var bate = go.transform.position; float melhor = 0;
      foreach (var e in new[] { -dir, Vector3.Cross(Vector3.up, dir), -Vector3.Cross(Vector3.up, dir), dir }) { go.transform.position = bate; Physics.SyncTransforms(); for (int s = 0; s < 25; s++) cc.Move(e * 0.12f + Vector3.down * 0.35f); var dd = go.transform.position - bate; dd.y = 0; melhor = Mathf.Max(melhor, dd.magnitude); if (melhor > 1f) break; }
      if (melhor < 0.25f) { nP++; sb.AppendLine($"PRESO {p[0]} fenda={melhorD:F2} pos=({bate.x:F2};{bate.y:F2};{bate.z:F2}) v{passo/0.02f:F0} parede={p[2]}"); }
    }
  }
  Object.DestroyImmediate(go);
  System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T14_preso_predios/troncos_teste.txt", sb.ToString());
  return $"troncos={nT} sondas={nS} presos={nP}";
}}
