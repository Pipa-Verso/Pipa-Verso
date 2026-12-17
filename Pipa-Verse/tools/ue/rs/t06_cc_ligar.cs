// 06/12 teste: liga o CharacterController e leva o jogador para a Arena; devolve onde ele está 2 s depois
using UnityEngine; using System.Collections;
public static class Script { public static string Run() { if (!Application.isPlaying) return "fora do Play";
  var j = PipaVerse.Jogador.Atual; var cc = j.GetComponent<CharacterController>(); bool antes = cc.enabled;
  cc.enabled = false; j.transform.position = new Vector3(371f, 0.3f, 49f); cc.enabled = true; Physics.SyncTransforms();
  j.StartCoroutine(Depois(j)); return $"cc antes={antes}; agora={cc.enabled} pos={j.transform.position}";
}
  static IEnumerator Depois(PipaVerse.Jogador j) { yield return new WaitForSeconds(2f); Debug.Log($"[T06d] 2 s depois pos={j.transform.position} cc={j.GetComponent<CharacterController>().enabled}"); }
}
