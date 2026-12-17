// 20/10/2026 bug cabelo: no avatar do JOGADOR, veste a camisa @ARG@ (ou mede, se vazio): ossos nulos do cabelo + materiais
using UnityEngine; using System.Linq; using PipaVerse.AvatarProprio;
public static class Script { public static string Run() {
  var ms = Object.FindObjectsByType<AvatarMontado>(FindObjectsSortMode.None).Where(a => a.GetComponent<PipaVerse.Avatares.TingirRoupas>() != null && a.GetComponent<PipaVerse.Avatares.TingirRoupas>().doJogador).ToList();
  if (ms.Count == 0) return "sem jogador"; var m = ms[0]; var arg = "@ARG@"; string s = "";
  if (arg.Length > 0) s += "vestiu=" + m.Vestir("WardrobeGear/" + arg) + " ";
  foreach (var kv in m.papeis) if (kv.Value == "cabelo" && kv.Key) { var r = (SkinnedMeshRenderer)kv.Key; s += $"{r.name}: nulos={r.bones.Count(b => b == null)} mat={r.sharedMaterial.name}; "; }
  return s + " f=" + Time.frameCount; } }
