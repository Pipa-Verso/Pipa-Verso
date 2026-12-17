using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.Linq;
// 21/10/2026 (Eduardo: "tirar essa textura escura"): piso da pista de skate (MAT_Pista_Piso) passa a usar as texturas da
// calçada Rua_Calcada_LajeNova, na mesma escala (2 m por repetição). Original em tools/agentes_20-10/piso_escuro/antes_pista.
public static class Script { public static string Run() {
  var o = new System.Text.StringBuilder();
  var cal = AssetDatabase.LoadAssetAtPath<Material>("Assets/PipaVerse/Cenario/ReeloCity/Materiais/Ruas/Rua_Calcada_LajeNova.mat");
  var pis = AssetDatabase.LoadAssetAtPath<Material>("Assets/PipaVerse/Environment/SkateParks/PISTA_SkateReelo/Materials/MAT_Pista_Piso.mat");
  if (!cal || !pis) return "material faltando";
  // densidade da UV do piso: metros por unidade de UV (área do mundo / área da UV)
  var mesh = AssetDatabase.LoadAllAssetsAtPath("Assets/PipaVerse/Environment/SkateParks/PISTA_SkateReelo/Models/SM_Pista_PISTA_SkateReelo.fbx").OfType<Mesh>().First(m => m.subMeshCount == 3 && !m.name.Contains("LOD"));
  var v = mesh.vertices; var uv = mesh.uv; var t = mesh.GetTriangles(1); double aw = 0, au = 0;
  for (int i = 0; i < t.Length; i += 3) { aw += Vector3.Cross(v[t[i+1]] - v[t[i]], v[t[i+2]] - v[t[i]]).magnitude / 2;
    var a = uv[t[i+1]] - uv[t[i]]; var b = uv[t[i+2]] - uv[t[i]]; au += Mathf.Abs(a.x * b.y - a.y * b.x) / 2; }
  float mpu = (float)System.Math.Sqrt(aw / au); float til = mpu / 2f;
  o.AppendLine("malha " + mesh.name + " área " + aw.ToString("F0") + " m², " + mpu.ToString("F2") + " m por UV -> tiling " + til.ToString("F2"));
  o.AppendLine("antes: shader=" + pis.shader.name + " tex=" + (pis.GetTexture("_BaseMap") ? pis.GetTexture("_BaseMap").name : "-") + " cor=" + pis.GetColor("_BaseColor") + " tiling=" + pis.GetTextureScale("_BaseMap"));
  pis.shader = cal.shader; pis.CopyPropertiesFromMaterial(cal);
  pis.SetTextureScale("_BaseMap", new Vector2(til, til)); pis.SetTextureOffset("_BaseMap", Vector2.zero);
  pis.EnableKeyword("_NORMALMAP"); EditorUtility.SetDirty(pis); AssetDatabase.SaveAssets();
  o.AppendLine("depois: tex=" + (pis.GetTexture("_BaseMap") ? pis.GetTexture("_BaseMap").name : "-") + " nrm=" + (pis.GetTexture("_BumpMap") ? pis.GetTexture("_BumpMap").name : "-") + " cor=" + pis.GetColor("_BaseColor") + " tiling=" + pis.GetTextureScale("_BaseMap"));
  var cena = EditorSceneManager.GetActiveScene(); o.AppendLine("cena suja=" + cena.isDirty + " salva=" + (cena.isDirty ? EditorSceneManager.SaveScene(cena) : true));
  return o.ToString(); }}
