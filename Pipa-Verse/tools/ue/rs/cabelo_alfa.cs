// #1: alfa da textura do cabelo (se legível) e propriedades float/cor do material MegaHair.
using UnityEngine; using System.Linq; using System.Text;
public static class Script { public static string Run() { if (!Application.isPlaying) return "fora do Play"; var sb = new StringBuilder();
  var j = Object.FindFirstObjectByType<PipaVerse.Jogador>();
  var av = Object.FindObjectsByType<PipaVerse.Avatares.AvatarJogador>(FindObjectsSortMode.None).Where(a => a.GetComponent<PipaVerse.Morador>() == null && a.Raiz).OrderBy(a => (a.Raiz.position - j.transform.position).sqrMagnitude).First();
  var m = av.Raiz.GetComponentsInChildren<Renderer>(true).SelectMany(r => r.sharedMaterials).First(x => x && x.shader.name.Contains("MegaHair"));
  sb.Append($"{m.name} shader {m.shader.name} passes {m.passCount}: {string.Join(",", Enumerable.Range(0, m.passCount).Select(i => m.GetPassName(i)))} | ");
  var sh = m.shader; for (int i = 0; i < sh.GetPropertyCount(); i++) { var n = sh.GetPropertyName(i); var t = sh.GetPropertyType(i);
    if (t == UnityEngine.Rendering.ShaderPropertyType.Float || t == UnityEngine.Rendering.ShaderPropertyType.Range) sb.Append($"{n}={m.GetFloat(n):F2} ");
    else if (t == UnityEngine.Rendering.ShaderPropertyType.Color) sb.Append($"{n}={m.GetColor(n)} "); }
  var tex = m.GetTexture("_AlbedoTransparency") as Texture2D;
  sb.Append($"| albedo legível={tex?.isReadable} ");

  return sb.ToString(); } }
