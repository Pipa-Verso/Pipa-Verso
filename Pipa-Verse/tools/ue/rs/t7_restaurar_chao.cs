// T7 (20/10): devolve Patamar_Medio e Chao_Nivel_Baixo ao estado de ANTES do T7 (backup em T7_rua_curva/antes), para o recorte final
// (a 2ª passada cortou o muro de arrimo da curva). Ninguém mais mexeu nessas malhas depois da 1ª passada (contagem conferida). Salva a cena.
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.IO;
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying) return "ERRO: em Play";
  var A = "D:/Pipa Verse/Pipa-Verse/tools/agentes_20-10/T7_rua_curva/antes/"; var ln = GameObject.Find("ReeloCityBairros").transform.Find("Bairro_LajeNova"); var s = "";
  foreach (var (obj, bk, esp) in new[] { ("Patamar_Medio", "Bairro_LajeNova__Patamar_Medio__T12_Patamar_Medio_corte.asset", 15159), ("Chao_Nivel_Baixo", "Bairro_LajeNova__Chao_Nivel_Baixo__Bairro_LajeNova_Chao_Nivel_Baixo.asset", 22179) }) {
    var t = ln.Find(obj); var m = t.GetComponent<MeshFilter>().sharedMesh; if (m.vertexCount != esp) return $"ABORTADO: {obj} mudou ({m.vertexCount})";
    var ap = AssetDatabase.GetAssetPath(m); File.Copy(A + bk, Path.GetFullPath(ap), true); AssetDatabase.ImportAsset(ap, ImportAssetOptions.ForceUpdate);
    var m2 = AssetDatabase.LoadAssetAtPath<Mesh>(ap); t.GetComponent<MeshFilter>().sharedMesh = m2; var mc = t.GetComponent<MeshCollider>(); if (mc) { mc.sharedMesh = null; mc.sharedMesh = m2; }
    s += $"{obj}: {esp} -> {m2.vertexCount} | "; }
  var c = ln.gameObject.scene; EditorSceneManager.MarkSceneDirty(c); return s + "salva=" + EditorSceneManager.SaveScene(c);
} }
