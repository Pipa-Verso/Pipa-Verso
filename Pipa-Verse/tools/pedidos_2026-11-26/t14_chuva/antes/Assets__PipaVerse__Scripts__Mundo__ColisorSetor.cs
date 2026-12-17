using System.Collections.Generic;
using UnityEngine;

namespace PipaVerse.Mundo
{
    /// <summary>
    /// 06/11/2026 (agente SS, cidade por partes): marca de um colisor que ficou no núcleo quando o visual do mesmo objeto foi para
    /// uma cena de setor (WebSetoresCenas.Separar cria um objeto "&lt;nome&gt;_colisor" só com o colisor). Os sistemas que liam o
    /// Renderer do PRÓPRIO colisor (material do chão para passos, pegadas, pneus, chuva, poças, câmera que atravessa vidro/folha)
    /// passam a ler daqui o que o Renderer dizia antes de sair, calculado no pipeline com o objeto original. Sem esta marca (projeto
    /// do editor, objetos que nunca saíram) tudo continua lendo o Renderer como antes.
    /// </summary>
    [DisallowMultipleComponent]
    public class ColisorSetor : MonoBehaviour
    {
        /// <summary>Nomes dos sharedMaterials do Renderer que ficava no mesmo objeto do colisor (vazio = não tinha Renderer).</summary>
        public string[] materiais = new string[0];
        /// <summary>ChuvaPocas: o Renderer do colisor (ou do pai) era chão de rua/calçada (ChuvaChao.EhChaoDeRua).</summary>
        public bool chaoDeRua;
        /// <summary>CAM-04 (MarcadorCameraAtravessa.Deve com o nome/pai e o Renderer originais): 1 atravessa, 0 bloqueia, -1 sem decisão.</summary>
        public sbyte camera = -1;

        /// <summary>A marca do colisor, se ele é um colisor separado do visual (null nos demais).</summary>
        public static ColisorSetor De(Collider c) => c != null && c.TryGetComponent<ColisorSetor>(out var m) ? m : null;

        /// <summary>
        /// Nome do 1º material (o <c>sharedMaterial</c>) do Renderer do colisor: o do Renderer quando ele está ali; o gravado na marca
        /// quando o visual foi para uma cena de setor; null quando não há nenhum dos dois.
        /// </summary>
        public static string NomeMaterial(Collider c)
        {
            if (c == null) return null;
            var r = c.GetComponent<Renderer>();
            if (r != null) return r.sharedMaterial != null ? r.sharedMaterial.name : null;
            var m = De(c);
            return m != null && m.materiais != null && m.materiais.Length > 0 && !string.IsNullOrEmpty(m.materiais[0]) ? m.materiais[0] : null;
        }

        /// <summary>Nomes de todos os materiais do Renderer do colisor (do Renderer ou da marca), em <paramref name="saida"/> (limpa antes).</summary>
        public static void NomesMateriais(Collider c, List<string> saida)
        {
            saida.Clear();
            if (c == null) return;
            var r = c.GetComponent<Renderer>();
            if (r != null) { foreach (var mt in r.sharedMaterials) if (mt != null) saida.Add(mt.name); return; }
            var m = De(c);
            if (m != null && m.materiais != null) foreach (var n in m.materiais) if (!string.IsNullOrEmpty(n)) saida.Add(n);
        }

        /// <summary>
        /// Pipeline (WebSetoresCenas.Separar), ANTES de tirar o colisor do objeto original: grava o que os sistemas leriam do original.
        /// </summary>
        public static void Preencher(Collider original, ColisorSetor m)
        {
            var r = original.GetComponent<Renderer>();
            if (r != null)
            {
                var mats = r.sharedMaterials; m.materiais = new string[mats.Length];
                for (int i = 0; i < mats.Length; i++) m.materiais[i] = mats[i] != null ? mats[i].name : "";
            }
            else m.materiais = new string[0];
            m.chaoDeRua = GTA4.ChuvaPocas.ChaoDeRuaDoColisor(original);
            m.camera = (sbyte)(GTA4.MarcadorCameraAtravessa.DevePadrao(original) ? 1 : 0);
        }
    }
}
