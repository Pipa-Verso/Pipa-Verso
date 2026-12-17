// #7: confere, por ficha, se os materiais gravados (dump json) batem com os do avatar vivo (mesma posição de submalha).
using UnityEngine; using System.Linq; using System.Text; using System.IO;
public static class Script { public static string Run() { if (!Application.isPlaying) return "fora do Play"; var sb = new StringBuilder(); int ok = 0, ruim = 0;
  foreach (var m in Object.FindObjectsByType<PipaVerse.Morador>(FindObjectsSortMode.None)) {
    var av = m.GetComponent<PipaVerse.Avatares.AvatarJogador>(); if (av == null || av.Raiz == null) continue;
    var slug = PipaVerse.Avatares.NpcsGenies.Slug(m.name); var arq = "D:/Pipa Verse/Pipa-Verse/tools/multidao/dump/" + slug + ".json"; if (!File.Exists(arq)) continue;
    var js = Newtonsoft.Json.Linq.JObject.Parse(File.ReadAllText(arq)); var gravados = js["submalhas"].Where(x => (int)x["fonte"] < 1000).Select(x => (string)x["mat"]).ToList();
    var smr = av.Raiz.GetComponentsInChildren<SkinnedMeshRenderer>(true).Where(s => s.sharedMesh).OrderByDescending(s => s.sharedMesh.vertexCount).First();
    var vivos = smr.sharedMaterials.Select(x => x ? x.name : "").ToList();
    bool igual = gravados.Count == vivos.Count && gravados.Zip(vivos, (a, b) => a == b).All(x => x);
    if (igual) ok++; else { ruim++; sb.Append($"{slug}: gravado [{string.Join(",", gravados)}] vivo [{string.Join(",", vivos)}] || "); } }
  return $"iguais {ok}, diferentes {ruim} | " + sb; } }
