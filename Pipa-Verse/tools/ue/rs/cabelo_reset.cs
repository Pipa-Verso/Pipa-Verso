using UnityEngine; using System.Linq; using System.Reflection;
public static class Script { public static string Run() { if (!Application.isPlaying) return "fora";
  var jd = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var ft = jd.GetType().GetField("tela", BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Public); if (ft != null) ft.SetValue(jd, System.Enum.Parse(ft.FieldType, "Jogo"));
  var mm = jd.GetType().GetField("menu", BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Public)?.GetValue(jd); mm?.GetType().GetMethod("Mostrar", new[] { typeof(bool), typeof(bool), typeof(bool) })?.Invoke(mm, new object[] { false, false, false });
  Time.timeScale = 1f;
  var t = System.AppDomain.CurrentDomain.GetAssemblies().SelectMany(a => { try { return a.GetTypes(); } catch { return new System.Type[0]; } }).First(x => x.Name == "DynamicsStructure");
  var reset = t.GetMethod("ResetParticlesToHomeTransforms", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance); int n = 0;
  foreach (var d in Object.FindObjectsByType(t, FindObjectsSortMode.None)) { var c = (Component)d; if (c.transform.root.name != "Jogador") continue; reset.Invoke(d, reset.GetParameters().Length == 0 ? null : new object[reset.GetParameters().Length]); n++; }
  return $"despausado; {n} estruturas recolocadas no repouso"; } }
