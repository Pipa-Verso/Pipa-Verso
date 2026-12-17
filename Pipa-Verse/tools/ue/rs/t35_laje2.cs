using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic;
public static class Script { public static string Run() {
  var s = new List<string>();
  foreach (var n in new[]{"Laje_Principal_Base","Laje_Caixa_e_Floreiras","Escada_Laje","Guarda_corpos"}) {
    var t = GameObject.Find("ReeloCityBairros/Bairro_LajeNova/" + n).transform; var mf = t.GetComponent<MeshFilter>(); var m = mf.sharedMesh;
    s.Add($"{n} lp{t.localPosition:F3} lr{t.localEulerAngles:F1} ls{t.localScale:F4} pai{t.parent.position:F2}/{t.parent.lossyScale:F3} meshBounds{m.bounds.min:F2}..{m.bounds.max:F2} v{m.vertexCount} sub{m.subMeshCount} asset:{AssetDatabase.GetAssetPath(m)} mats:{string.Join(",", t.GetComponent<MeshRenderer>().sharedMaterials.Select(x=>x?x.name:"-"))}");
  }
  return string.Join(" | ", s); } }
