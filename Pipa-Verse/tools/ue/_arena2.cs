var rt = UnityEngine.Object.FindObjectsByType<PipaVerse.PovoarArenaRuntime>(UnityEngine.FindObjectsSortMode.None);
var pts = UnityEngine.Object.FindObjectsByType<PipaVerse.PontoPovoar>(UnityEngine.FindObjectsInactive.Include, UnityEngine.FindObjectsSortMode.None);
int vivos = 0; foreach (var m in UnityEngine.Object.FindObjectsByType<PipaVerse.Morador>(UnityEngine.FindObjectsSortMode.None)) if ((m.transform.position - new UnityEngine.Vector3(437,3,-12)).magnitude < 40) vivos++;
return "runtime=" + rt.Length + " pontos=" + pts.Length + " moradores a 40 m da arena=" + vivos;
