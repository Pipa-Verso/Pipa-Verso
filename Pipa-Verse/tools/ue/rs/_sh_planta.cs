using UnityEngine; using UnityEditor; using System.Linq;
public static class Script { public static string Run() { var sh = Shader.Find("PipaVerse/PlantaAquatica"); return "planta erro=" + ShaderUtil.ShaderHasError(sh) + " " + string.Join(" / ", ShaderUtil.GetShaderMessages(sh).Select(m => m.message + " l" + m.line)); } }
