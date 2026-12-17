using UnityEngine; using System.Linq;
public static class Script { public static string Run() { var sb = new System.Text.StringBuilder();
  foreach (var s in PipaVerse.Avatares.NpcsGenies.TodasSpecs) { string idade = s.corCabelo == "#BDBDBD" ? "idoso" : s.altura < 1.5f ? "criança" : "adulto";
    sb.Append($"{s.nome}|{s.genero}|{s.altura:F2}|{idade}|{string.Join("+", s.roupas ?? new string[0])}|{s.referencia}\n"); }
  System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/ue/specs_npcs.txt", sb.ToString()); return "ok " + PipaVerse.Avatares.NpcsGenies.TodasSpecs.Length; } }
