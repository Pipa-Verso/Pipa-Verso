if (!UnityEditor.EditorApplication.isPlaying) return "parado";
var sb = new System.Text.StringBuilder();
for (int i = 0; i < UnityEngine.SceneManagement.SceneManager.sceneCount; i++) { var s = UnityEngine.SceneManagement.SceneManager.GetSceneAt(i); sb.Append(s.name + "(raizes " + s.rootCount + ", carregada " + s.isLoaded + ") "); }
int rend = UnityEngine.Object.FindObjectsByType<UnityEngine.Renderer>(UnityEngine.FindObjectsInactive.Include, UnityEngine.FindObjectsSortMode.None).Length;
int gos = UnityEngine.Object.FindObjectsByType<UnityEngine.Transform>(UnityEngine.FindObjectsInactive.Include, UnityEngine.FindObjectsSortMode.None).Length;
long mb = 1024 * 1024;
sb.Append("| renderers=" + rend + " transforms=" + gos + " | alocado=" + (UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong() / mb) + " MB reservado=" + (UnityEngine.Profiling.Profiler.GetTotalReservedMemoryLong() / mb) + " MB | texturas=" + ((long)UnityEngine.Texture.currentTextureMemory / mb) + " MB | malhas=" + UnityEngine.Resources.FindObjectsOfTypeAll<UnityEngine.Mesh>().Length + " | processo=" + (System.Diagnostics.Process.GetCurrentProcess().WorkingSet64 / mb) + " MB | menuLeve=" + PipaVerse.Demo.TelaAbertura.MenuAberto);
var j = UnityEngine.Object.FindFirstObjectByType<PipaVerse.Jogo>(); sb.Append(" jogo=" + (j != null));
return sb.ToString();
