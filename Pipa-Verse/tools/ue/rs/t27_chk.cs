using UnityEngine; using UnityEditor; using System.Linq; using System.Reflection;
public static class Script { public static string Run() {
  var asm = System.AppDomain.CurrentDomain.GetAssemblies().First(a => a.GetName().Name == "Assembly-CSharp");
  var t = asm.GetType("PipaVerse.CicloDiaNoite"); var f = t.GetMethod("AdicionarLampada", BindingFlags.NonPublic|BindingFlags.Instance); var k = t.GetField("LUZES_POSTE", BindingFlags.NonPublic|BindingFlags.Static);
  var dll = System.IO.File.GetLastWriteTime("Library/ScriptAssemblies/Assembly-CSharp.dll"); var src = System.IO.File.GetLastWriteTime("Assets/PipaVerse/Scripts/GTA4/Mundo/ChuvaGotas.cs");
  return "play=" + EditorApplication.isPlaying + " compilando=" + EditorApplication.isCompiling + " AdicionarLampada=" + (f==null?"null":string.Join(",", f.GetParameters().Select(p=>p.ParameterType.Name))) + " LUZES_POSTE=" + k?.GetValue(null) + " dll=" + dll.ToString("HH:mm:ss") + " chuvaSrc=" + src.ToString("HH:mm:ss");
}}
