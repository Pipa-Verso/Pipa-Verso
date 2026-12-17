using System.Collections.Generic; using System.IO; using System.Linq; using System.Text.RegularExpressions; using UnityEngine;
public static class Script { public static string Run() {
  var gps = Object.FindFirstObjectByType<PipaVerse.UI.GpsMapa>();
  var foto = (PipaVerse.UI.FotoAerea)typeof(PipaVerse.UI.GpsMapa).GetField("foto", System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).GetValue(gps);
  var rt = foto.textura; var ant = RenderTexture.active; RenderTexture.active = rt;
  var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false); tex.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0); tex.Apply(); RenderTexture.active = ant;
  File.WriteAllBytes(Path.GetFullPath("../tools/historia/fotos/aerea.png"), tex.EncodeToPNG()); Object.Destroy(tex);
  var vila = GameObject.Find("ReeloCityBairros").transform.Find("Bairro_Vila/Vila_Casas");
  var grupos = new Dictionary<string, Bounds>(); var portas = new Dictionary<string,int>();
  foreach (Transform t in vila) { var m = Regex.Match(t.name, @"Casa_(G\d+)"); if (!m.Success) continue; var id = m.Groups[1].Value;
    foreach (var r in t.GetComponentsInChildren<Renderer>()) { if (grupos.TryGetValue(id, out var b)) { b.Encapsulate(r.bounds); grupos[id] = b; } else grupos[id] = r.bounds; }
    if (t.name.Contains("Porta")) portas[id] = (portas.TryGetValue(id, out var k) ? k : 0) + 1; }
  var sb = new System.Text.StringBuilder(); sb.Append($"{foto.x0};{foto.z0};{foto.escala};{rt.width};{rt.height}\n");
  foreach (var kv in grupos) { var c = kv.Value.center; var px = foto.ParaPixel(c); sb.Append($"{kv.Key};{c.x:F1};{c.z:F1};{kv.Value.size.x:F1};{kv.Value.size.y:F1};{kv.Value.size.z:F1};{px.x:F0};{px.y:F0};{(portas.TryGetValue(kv.Key,out var p)?p:0)}\n"); }
  var sp = foto.ParaPixel(new Vector3(4f,0,56.5f)); sb.Append($"SPAWN;4;56.5;0;0;0;{sp.x:F0};{sp.y:F0};0\n");
  File.WriteAllText(Path.GetFullPath("../tools/historia/fotos/casas_vila.csv"), sb.ToString());
  return "ok " + grupos.Count + " casas, rt " + rt.width + "x" + rt.height; } }
