// 29/10/2026 (cenário T14): SÓ LEITURA — as 2752 peças da 1ª tentativa continuam com malha de face dupla (não convexas)? árvores do 21/10
using UnityEngine; using System.Linq; using System.Text;
public static class Script { public static string Run() { var sb = new StringBuilder(); int tot = 0, cvx = 0, dupla = 0, falta = 0;
  foreach (var l in System.IO.File.ReadAllLines("D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T14_preso_predios/antes/colisores_convertidos.txt")) {
    var p = l.Split('\t'); if (p.Length < 2) continue; tot++; var go = GameObject.Find(p[0]); if (!go) { falta++; continue; }
    var mc = go.GetComponents<MeshCollider>().ElementAtOrDefault(int.Parse(p[1])); if (!mc) { falta++; continue; } if (mc.convex) cvx++; if (mc.sharedMesh && mc.sharedMesh.name.Contains("_T14dupla")) dupla++; }
  sb.AppendLine($"peças da lista: {tot}; convexas hoje: {cvx}; com face dupla: {dupla}; não achadas: {falta}");
  foreach (var n in new[] { "ReeloCityBairros/Bairro_Centro/Palmeira_362", "ReeloCityBairros/Bairro_Centro/Arvore_278" }) { var g = GameObject.Find(n); sb.AppendLine(n + " " + (g ? g.transform.position.ToString("F3") : "não achei")); }
  return sb.ToString(); } }
