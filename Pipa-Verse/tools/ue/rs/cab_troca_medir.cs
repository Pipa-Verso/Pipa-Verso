// 20/10/2026 bug cabelo: ossos do cabelo vestido — nulos e fora do repouso da peça
using UnityEngine; using System.Linq; using PipaVerse.AvatarProprio;
public static class Script { public static string Run() {
  var m = GameObject.Find("TesteCabeloTroca").GetComponent<AvatarMontado>();
  var cat = CatalogoAvatar.Instancia; var s = "f=" + Time.frameCount;
  var hid = m.pecas.First(p => cat.Entrada(p)?.tipo == TipoPeca.Cabelo); var peca = cat.Peca(hid);
  var rep = peca.ossosExtras.ToDictionary(o => o.nome, o => o.posicao);
  foreach (var kv in m.papeis) { if (kv.Value != "cabelo" || kv.Key == null) continue; var r = (SkinnedMeshRenderer)kv.Key;
    int nulos = r.bones.Count(b => b == null), inativos = r.bones.Count(b => b != null && !b.gameObject.activeInHierarchy), errados = 0; float pior = 0;
    foreach (var b in r.bones) if (b != null && rep.TryGetValue(b.name, out var p)) { float d = (b.localPosition - p).magnitude * 100f; if (d > 0.1f) errados++; pior = Mathf.Max(pior, d); }
    s += $" | {peca.nome}/{r.name}: ossos={r.bones.Length} nulos={nulos} inativos={inativos} foraDoRepouso={errados} pior={pior:F2}cm"; }
  int dyn = m.GetComponentsInChildren<Transform>(true).Count(t => t.name.Contains("Dyn"));
  return s + " | ossosDyn na hierarquia=" + dyn; } }
