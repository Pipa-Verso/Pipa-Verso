using UnityEngine;
using System.Linq;
using System.Text;
using PipaVerse.AvatarProprio;
public static class Script { public static string Run() {
  var cat = CatalogoAvatar.Instancia; var sb = new StringBuilder();
  string[] ids = { "AvatarBase/recmDqoKYpEG1TQV", "AvatarBase/recmdZ4c4ENEO817", "WardrobeGear/d506d6266ee70d95", "ReeloWear/Moletom_M1", "WardrobeGear/14e98fd6ddf3e80b" };
  foreach (var id in ids) {
    var p = cat.Peca(id); if (p == null) { sb.AppendLine(id + " NULL"); continue; }
    sb.AppendLine($"{id} {p.nome} cat={p.categoria} partes={p.partes.Count} partesM={p.partesMasculino.Count}");
    for (int i = 0; i < p.partes.Count; i++) { var pa = p.partes[i]; sb.AppendLine($"   parte {i} papel={pa.papel} tris={(pa.malha? pa.malha.triangles.Length/3:0)} mat={(pa.material?pa.material.name:"")} malha={(pa.malha?pa.malha.name:"")}"); }
    for (int i = 0; i < p.partesMasculino.Count; i++) { var pa = p.partesMasculino[i]; sb.AppendLine($"   parteM {i} papel={pa.papel} tris={(pa.malha? pa.malha.triangles.Length/3:0)} mat={(pa.material?pa.material.name:"")}"); }
    foreach (var g in p.escondeBase.GroupBy(k => k / 1000000)) sb.AppendLine($"   esconde parte {g.Key}: {g.Count()}");
    foreach (var g in p.escondeBaseMasculino.GroupBy(k => k / 1000000)) sb.AppendLine($"   escondeM parte {g.Key}: {g.Count()}");
  }
  return sb.ToString(); } }
