// T22: grava vértices/triângulos das 2 malhas > 300 mil tris (Digo novo, estátua do Digo) para análise FORA do Unity. SÓ LEITURA da cena.
using UnityEngine; using UnityEditor; using System.IO;
public static class Script { public static string Run() {
  const string DIR = "D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T22_barbearia_lowpoly/";
  string s = "";
  foreach (var l in File.ReadAllLines(DIR + "mapa_lista_b2.tsv")) {
    var c = l.Split('\t'); if (!(c[2].Contains("digo_novo.glb") || c[2].Contains("EstatuaDigo.glb"))) continue;
    if (!GlobalObjectId.TryParse(c[0], out var gid)) continue; var m = GlobalObjectId.GlobalObjectIdentifierToObjectSlow(gid) as Mesh; if (!m) continue;
    var nome = Path.GetFileNameWithoutExtension(c[2]); var V = m.vertices; var T = m.triangles;
    using (var w = new BinaryWriter(File.Open(DIR + "grande_" + nome + ".bin", FileMode.Create))) {
      w.Write(V.Length); w.Write(T.Length); w.Write(float.Parse(c[3], System.Globalization.CultureInfo.InvariantCulture));
      foreach (var v in V) { w.Write(v.x); w.Write(v.y); w.Write(v.z); } foreach (var t in T) w.Write(t); }
    s += $"{nome} v={V.Length} t={T.Length / 3}\n";
  }
  return s;
}}
