if (!UnityEditor.EditorApplication.isPlaying) return "parado";
var t = typeof(PipaVerse.MoradorInfo).Assembly.GetType("PipaVerse.Demo.TelaAbertura");
if (t == null) foreach (var x in typeof(PipaVerse.MoradorInfo).Assembly.GetTypes()) if (x.Name == "TelaAbertura") t = x;
var m = t.GetMethod("AoCarregar", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic);
var d = (UnityEngine.Events.UnityAction<UnityEngine.SceneManagement.Scene, UnityEngine.SceneManagement.LoadSceneMode>)System.Delegate.CreateDelegate(typeof(UnityEngine.Events.UnityAction<UnityEngine.SceneManagement.Scene, UnityEngine.SceneManagement.LoadSceneMode>), m);
UnityEngine.SceneManagement.SceneManager.sceneLoaded -= d; UnityEngine.SceneManagement.SceneManager.sceneLoaded += d;
return "hack da TelaAbertura inscrito: " + t.FullName;
