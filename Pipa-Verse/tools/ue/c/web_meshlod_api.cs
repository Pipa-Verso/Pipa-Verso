var t = typeof(UnityEditor.Editor).Assembly.GetType("UnityEditor.MeshLodUtility");
var s = "";
foreach (var m in t.GetMethods(System.Reflection.BindingFlags.Public|System.Reflection.BindingFlags.Static)) s += m.ToString() + " | ";
var f = typeof(UnityEditor.Editor).Assembly.GetType("UnityEditor.MeshLodUtility+LodGenerationFlags");
if (f != null) s += " flags: " + string.Join(",", System.Enum.GetNames(f));
foreach (var m in typeof(Mesh).GetMethods()) if (m.Name.Contains("Lod")) s += " ; " + m.ToString();
return s;
