var sb = new System.Text.StringBuilder();
foreach (var n in new[]{"A","B","C","D"}) {
 var go = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>("Assets/PipaVerse/Cenario/CasasFavelaLN/CasaFavela_" + n + ".glb");
 foreach (var r in go.GetComponentsInChildren<UnityEngine.MeshRenderer>(true)) if (r.name == "COL") { UnityEditor.AssetDatabase.TryGetGUIDAndLocalFileIdentifier(r, out string gu, out long id); sb.Append(n + ":" + gu + ":" + id + " "); }
}
return sb.ToString();
