using UnityEngine; using System.Linq; using System.Reflection;
public static class Script { const string ARG = "@ARG@";
  [System.Serializable] class MJ { public float[] uv, normais; }
  public static string Run() {
  var g = Object.FindObjectsByType<PipaVerse.Morador>(FindObjectsSortMode.None).First(m => m.name.Contains("Gari varrendo"));
  var vp = g.GetComponent<PipaVerse.VarredorPraca>();
  var vas = (Transform)typeof(PipaVerse.VarredorPraca).GetField("vassoura", BindingFlags.Instance|BindingFlags.NonPublic).GetValue(vp);
  var mesh = vas.GetComponentInChildren<MeshFilter>().sharedMesh; var r = vas.GetComponentInChildren<MeshRenderer>();
  var d = JsonUtility.FromJson<MJ>(System.IO.File.ReadAllText("D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Resources/Varrer/vassoura_gari.json"));
  var uv = new Vector2[mesh.vertexCount]; for (int i = 0; i < uv.Length; i++) uv[i] = new Vector2(d.uv[2*i], ARG.Contains("flip") ? 1f - d.uv[2*i+1] : d.uv[2*i+1]); mesh.uv = uv;
  if (ARG.Contains("recalc")) mesh.RecalculateNormals(); else { var n = new Vector3[mesh.vertexCount]; for (int i = 0; i < n.Length; i++) n[i] = new Vector3(d.normais[3*i], d.normais[3*i+1], d.normais[3*i+2]); mesh.normals = n; }
  var tex = r.sharedMaterial.HasProperty("_BaseMap") ? r.sharedMaterial.GetTexture("_BaseMap") : r.sharedMaterial.GetTexture("baseColorTexture");
  var m = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = "vassoura_gari" };
  m.SetTexture("_BaseMap", tex); m.SetColor("_BaseColor", Color.white); m.SetFloat("_Smoothness", 0.2f); m.SetFloat("_Metallic", 0f);
  m.SetFloat("_AlphaClip", 1f); m.SetFloat("_Cutoff", 0.4f); m.EnableKeyword("_ALPHATEST_ON"); m.SetFloat("_Cull", ARG.Contains("dupla") ? 0f : 2f);
  r.sharedMaterial = m; return "modo " + ARG + " tex " + (tex ? tex.name : "null"); } }
