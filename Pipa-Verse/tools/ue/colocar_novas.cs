if (UnityEditor.EditorApplication.isPlaying) return "em play";
int antes = UnityEngine.GameObject.Find("EscadasMao").transform.childCount;
bool ok = UnityEditor.EditorApplication.ExecuteMenuItem("Pipa Verse/Escadas/Colocar escadas de agarrar novas");
var raiz = UnityEngine.GameObject.Find("EscadasMao").transform;
return "ok=" + ok + " filhos antes=" + antes + " depois=" + raiz.childCount + " tem4089=" + (raiz.Find("EscadaMao_4089") != null) + " vao4089=" + (raiz.Find("VaoMureta_4089") != null)
  + " mureta_a=" + (UnityEngine.GameObject.Find("Colisao/Cuboid_842_a") != null) + " mureta_b=" + (UnityEngine.GameObject.Find("Colisao/Cuboid_842_b") != null) + " mureta_inteira=" + (UnityEngine.GameObject.Find("Colisao/Cuboid_842") != null);
