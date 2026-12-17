// Pedido 11/12 item 6: o topo do bloco novo (T35_Base_Cerca_frente) fica na frente da balaustrada, fora do piso da laje — é a capa do muro:
// vai com o material do muro (o lado da laje, submalha 1) em vez do piso areia (de longe virava uma risca clara no alto do muro)
using UnityEngine; using UnityEditor.SceneManagement;
public static class Script { public static string Run() {
  var B = GameObject.Find("ReeloCityBairros/Bairro_LajeNova"); var g = B.transform.Find("T35_Base_Cerca_frente"); var laje = B.transform.Find("Laje_Principal_Base"); if (!g || !laje) return "faltou objeto";
  var lado = laje.GetComponent<Renderer>().sharedMaterials[1]; g.GetComponent<Renderer>().sharedMaterials = new[]{ lado, lado }; EditorSceneManager.MarkSceneDirty(B.scene); return "topo com " + lado.name; } }
