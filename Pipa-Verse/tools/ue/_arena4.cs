var pts = UnityEngine.Object.FindObjectsByType<PipaVerse.PontoPovoar>(UnityEngine.FindObjectsInactive.Include, UnityEngine.FindObjectsSortMode.None);
int ativos = 0; foreach (var p in pts) if (p.gameObject.activeInHierarchy) ativos++;
var r = UnityEngine.GameObject.Find("PovoarArena"); int filhos = r != null ? r.GetComponentsInChildren<UnityEngine.Transform>(true).Length : -1;
return "PontoPovoar total=" + pts.Length + " ativos=" + ativos + " | objetos sob PovoarArena=" + filhos + " cena ativa=" + UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
