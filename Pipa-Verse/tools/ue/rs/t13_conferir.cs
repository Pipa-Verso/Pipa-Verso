// T13: confere que SomVeiculos compilou e que os laços carregam (fora do Play)
using UnityEngine;
public static class Script { public static string Run() {
  var t = System.Type.GetType("PipaVerse.Audio.SomVeiculos, Assembly-CSharp");
  string s = "tipo=" + (t != null);
  foreach (var n in new[] { "veiculo_carro_a", "veiculo_carro_b", "veiculo_pesado" }) { var c = Resources.Load<AudioClip>("SomVeiculos/" + n); s += $" | {n}: {(c != null ? $"{c.length:F2}s {c.frequency}Hz ch={c.channels} load={c.loadType}" : "NULL")}"; }
  s += " | json=" + (Resources.Load<TextAsset>("SomVeiculos/ajustes_som_veiculos") != null);
  var mx = Resources.Load<UnityEngine.Audio.AudioMixer>("Audio/MixerPipaVerse"); var g = mx != null ? mx.FindMatchingGroups("Master/Veiculos") : null;
  s += " | grupoVeiculos=" + (g != null && g.Length > 0);
  return s; } }
