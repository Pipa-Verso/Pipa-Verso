// [09/12/2026] rede 0812: os blocos do Blender não tinham o terreno da Laje Nova (~12 m) nem bancos/pedras/pista de skate.
// Para cada poste do rede_unity.json: pé = superfície real da cena (sem a rede); poste (cápsula r 0,2 do pé+0,25 até o fio+0,4)
// não pode tocar nada; se tocar, procura o ponto livre mais perto (anéis de 0,5 m até 4 m, 24 direções) com superfície a menos de 1 m da original.
// Grava tools/energia/rede_0812/unity/pes_unity.json: [{i,x,z,pe,dx}] (pe = nova cota do pé; a altura fio-pé do projeto é mantida).
using UnityEngine; using System.Text; using System.Linq; using System.IO; using Newtonsoft.Json.Linq; using System.Collections.Generic;
public static class Script {
  const string U = "D:/Pipa Verse/Pipa-Verse/tools/energia/rede_0812/unity/";
  static readonly System.Text.RegularExpressions.Regex OBJ = new System.Text.RegularExpressions.Regex("Banco|PISTA|Skate|Mesa|Lixeira|Arvore|Tronco|Brinquedo|Quiosque", System.Text.RegularExpressions.RegexOptions.Compiled);
  static bool Rede(Collider c) => c.name.StartsWith("RE0812") || c.isTrigger;
  static float Sup(Vector3 p, out string nome) {
    float best = float.NegativeInfinity; nome = "-";
    foreach (var d in new[] { Vector3.zero, new Vector3(0.2f,0,0), new Vector3(-0.2f,0,0), new Vector3(0,0,0.2f), new Vector3(0,0,-0.2f) }) {
      foreach (var h in Physics.RaycastAll(new Vector3(p.x, 80f, p.z) + d, Vector3.down, 120f).Where(h => !Rede(h.collider)).OrderBy(h => h.distance)) { if (h.point.y > best) { best = h.point.y; nome = h.collider.name; } break; }
    }
    return best;
  }
  static Collider Bate(Vector3 p, float pe, float alto) {
    var cs = Physics.OverlapCapsule(new Vector3(p.x, pe + 0.45f, p.z), new Vector3(p.x, pe + alto, p.z), 0.2f).Where(c => !Rede(c)).ToArray();
    return cs.Length > 0 ? cs[0] : null;
  }
  public static string Run() {
    Physics.SyncTransforms();
    var J = JObject.Parse(File.ReadAllText(U + "rede_unity.json")); var saida = new JArray(); var sb = new StringBuilder(); int i = 0, movidos = 0, subidos = 0, falhas = 0;
    foreach (var p in J["postes"]) {
      var x = (float)p["x"]; var z = (float)p["z"]; float pe0 = (float)p["pe"], alto = (float)p["topo"] - pe0;
      var o = new Vector3(x, 0, z); float s0 = Sup(o, out var n0); var c0 = Bate(o, s0, alto); bool sobreObj = OBJ.IsMatch(n0); float ref0 = sobreObj ? pe0 : s0;
      Vector3 melhor = o; float sm = s0; string obs = c0 ? c0.name : (sobreObj ? "em cima de " + n0 : null); float dist = 0;
      if (c0 != null || sobreObj) {
        bool achou = false;
        for (float r = 0.5f; r <= 8.01f && !achou; r += 0.5f)
          for (int k = 0; k < 24 && !achou; k++) {
            float a = k * Mathf.PI * 2 / 24; var q = o + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * r;
            float s = Sup(q, out var nq); if (OBJ.IsMatch(nq) || Mathf.Abs(s - ref0) > 1f) continue;
            if (Bate(q, s, alto) == null) { melhor = q; sm = s; achou = true; dist = r; }
          }
        if (achou) movidos++; else { falhas++; sb.Append($"\n SEM LUGAR poste {i} {x:0.0};{z:0.0} bate {obs}"); }
        if (achou) sb.Append($"\n poste {i} {x:0.0};{z:0.0} batia em {obs}: andou {dist:0.0} m");
      }
      if (sm - pe0 > 0.3f) { subidos++; sb.Append($"\n poste {i} subiu {sm - pe0:0.00} m ({n0})"); }
      saida.Add(new JObject { ["i"] = i, ["x"] = System.Math.Round(melhor.x, 3), ["z"] = System.Math.Round(melhor.z, 3), ["pe"] = System.Math.Round(sm, 3), ["dx"] = dist });
      i++;
    }
    File.WriteAllText(U + "pes_unity.json", saida.ToString());
    return $"postes {i}: movidos {movidos}, subidos >0,3 m {subidos}, sem lugar {falhas}{sb}";
  }
}
