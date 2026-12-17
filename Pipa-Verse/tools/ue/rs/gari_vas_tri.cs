using UnityEngine; using System.Linq; using System.Reflection;
public static class Script { const string ARG = "@ARG@";
  [System.Serializable] class MJ { public int[] triangulos; }
  public static string Run() {
  var g = Object.FindObjectsByType<PipaVerse.Morador>(FindObjectsSortMode.None).First(m => m.name.Contains("Gari varrendo"));
  var vp = g.GetComponent<PipaVerse.VarredorPraca>();
  var vas = (Transform)typeof(PipaVerse.VarredorPraca).GetField("vassoura", BindingFlags.Instance|BindingFlags.NonPublic).GetValue(vp);
  var mf = vas.GetComponentInChildren<MeshFilter>(); var m = mf.sharedMesh;
  var t = JsonUtility.FromJson<MJ>(System.IO.File.ReadAllText("D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Resources/Varrer/vassoura_gari.json")).triangulos.Select(i => i / 3).ToArray();
  if (ARG == "inverter") for (int i = 0; i < t.Length; i += 3) { var x = t[i + 1]; t[i + 1] = t[i + 2]; t[i + 2] = x; }
  m.triangles = t; m.RecalculateBounds(); m.RecalculateTangents(); return "triângulos " + t.Length / 3 + " modo " + ARG + " verts " + m.vertexCount; } }
