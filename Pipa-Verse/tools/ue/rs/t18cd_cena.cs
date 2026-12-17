// t18: SÓ LÊ — cenas abertas e raízes
using UnityEngine; using UnityEngine.SceneManagement; using System.Linq;
public static class Script { public static string Run() { var s = ""; for (int i = 0; i < SceneManager.sceneCount; i++) { var c = SceneManager.GetSceneAt(i); s += c.path + " loaded=" + c.isLoaded + " raizes=" + (c.isLoaded ? string.Join(",", c.GetRootGameObjects().Take(30).Select(g => g.name)) : "") + " | "; } return s; } }
