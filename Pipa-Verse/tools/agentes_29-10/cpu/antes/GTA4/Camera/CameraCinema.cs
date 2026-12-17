using System;
using System.Collections.Generic;
using UnityEngine;

namespace PipaVerse.GTA4
{
    // CAM-05 — Câmera cinematográfica por nós. Origem: GTA IV common\data\trainCamNodes.txt (284 nós: x, y, z, distância de
    // detecção; −1 = padrão), agrupados por linha (metrô, trem, teleférico). A câmera salta para o nó mais próximo À FRENTE
    // do alvo e o observa passar. Aqui serve para: tecla de "câmera cinema" (rota do ônibus, elevador, avenidas) e cutscenes.
    public class NoCameraCinema : MonoBehaviour
    {
        [Tooltip("Linha/grupo (ex.: 'onibus', 'elevador_torre3', 'cutscene_missao2').")]
        public string linha = "ruas";
        [Tooltip("Distância de detecção (m). −1 = padrão do CameraCinema (como no trainCamNodes.txt).")]
        public float distanciaDeteccao = -1f;
        [Tooltip("Campo de visão neste nó (graus). 0 = mantém o da câmera.")]
        public float fov = 0f;
        [Tooltip("Cutscene: tempo neste nó (s).")]
        public float duracao = 3f;
        [Tooltip("Cutscene: para onde olhar (vazio = o alvo da sequência).")]
        public Transform olharPara;

        public static readonly List<NoCameraCinema> Todos = new List<NoCameraCinema>();
        void OnEnable() => Todos.Add(this);
        void OnDisable() => Todos.Remove(this);

        void OnDrawGizmos()
        {
            Gizmos.color = new Color(1f, 0.6f, 0.1f, 0.8f);
            Gizmos.DrawWireSphere(transform.position, 0.4f);
            if (distanciaDeteccao > 0f) { Gizmos.color = new Color(1f, 0.6f, 0.1f, 0.15f); Gizmos.DrawWireSphere(transform.position, distanciaDeteccao); }
        }
    }

    /// <summary>
    /// CAM-05 — Vai na câmera principal. Depois do CameraRig (LateUpdate) reposiciona a MESMA câmera no nó escolhido
    /// (nunca cria câmera nova nem RenderTexture). Desligado, o CameraRig volta a mandar no quadro seguinte.
    /// </summary>
    [DefaultExecutionOrder(870)]
    [RequireComponent(typeof(Camera))]
    public class CameraCinema : MonoBehaviour
    {
        // Tecla: a leitura fica no Jogo/Entrada (instrução no 05_jogador_mundo.md): chama CameraCinema.AlternarCinema().
        [Tooltip("Distância de detecção padrão (nó com −1).")]
        public float deteccaoPadrao = 45f;
        [Tooltip("Filtra a linha no modo livre (vazio = todas).")]
        public string linhaFiltro = "";
        [Tooltip("Altura do ponto que a câmera olha no alvo (m).")]
        public float alturaOlhar = 1.2f;
        [Tooltip("Suavização da rotação (1/s).")]
        public float suavizarGiro = 6f;
        [Tooltip("Troca de nó quando o alvo passa deste ângulo atrás do nó (graus entre a direção do movimento e o nó).")]
        public float anguloPassou = 110f;
        [Tooltip("Vazio = o Jogador da cena.")]
        public Transform alvo;

        public static CameraCinema Instancia { get; private set; }
        /// <summary>Câmera cinema ou cutscene no controle.</summary>
        public bool Ativa => modoLivre || sequencia != null;

        Camera cam; float fovBase; bool modoLivre;
        NoCameraCinema atual; Vector3 alvoAnt; Vector3 dirMov = Vector3.forward; Quaternion giro;
        // cutscene
        IList<NoCameraCinema> sequencia; int idx; float tNo; Transform alvoSeq; Action aoTerminar;

        void Awake() { cam = GetComponent<Camera>(); fovBase = cam.fieldOfView; Instancia = this; }

        /// <summary>Liga/desliga a câmera cinema livre (como o botão de câmera cinematográfica do GTA).</summary>
        public static void AlternarCinema() { if (Instancia != null) Instancia.Alternar(); }
        public void Alternar() { modoLivre = !modoLivre; atual = null; if (!modoLivre) Restaurar(); }

        /// <summary>Cutscene: passa pelos nós em ordem, cada um por sua duração, olhando para o alvo (ou o olharPara do nó).</summary>
        public void TocarSequencia(IList<NoCameraCinema> nos, Transform alvoCena, Action fim = null)
        {
            if (nos == null || nos.Count == 0) { fim?.Invoke(); return; }
            sequencia = nos; idx = 0; tNo = 0f; alvoSeq = alvoCena; aoTerminar = fim; giro = transform.rotation; atual = null;
        }

        /// <summary>Cutscene por linha: todos os nós da linha, ordenados pelo nome do objeto (No_01, No_02...).</summary>
        public void TocarLinha(string linha, Transform alvoCena, Action fim = null)
        {
            var l = NoCameraCinema.Todos.FindAll(n => n.linha == linha);
            l.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
            TocarSequencia(l, alvoCena, fim);
        }

        public void PararSequencia() { if (sequencia == null) return; sequencia = null; Restaurar(); var f = aoTerminar; aoTerminar = null; f?.Invoke(); }

        void Restaurar() { if (cam != null) cam.fieldOfView = fovBase; }

        void LateUpdate()
        {
            if (sequencia != null) { PassoSequencia(); return; }
            if (!modoLivre) return;
            if (alvo == null) { var j = FindFirstObjectByType<PipaVerse.Jogador>(); if (j != null) alvo = j.transform; else return; }

            var p = alvo.position;
            var mov = p - alvoAnt; mov.y = 0f; alvoAnt = p;
            if (mov.sqrMagnitude > 0.0004f) dirMov = Vector3.Slerp(dirMov, mov.normalized, 0.2f);

            if (atual == null || !Valido(atual, p, true)) atual = Escolher(p);
            if (atual == null) return;                                    // nenhum nó perto: fica a câmera normal
            Mirar(atual, atual.olharPara != null ? atual.olharPara.position : p + Vector3.up * alturaOlhar, false);
        }

        float Det(NoCameraCinema n) => n.distanciaDeteccao > 0f ? n.distanciaDeteccao : deteccaoPadrao;

        bool Valido(NoCameraCinema n, Vector3 p, bool jaEscolhido)
        {
            if (n == null || !n.isActiveAndEnabled) return false;
            if (!string.IsNullOrEmpty(linhaFiltro) && n.linha != linhaFiltro) return false;
            var d = n.transform.position - p; float dist = d.magnitude;
            if (dist > Det(n) * (jaEscolhido ? 1.25f : 1f)) return false;
            d.y = 0f;
            float ang = d.sqrMagnitude > 0.01f ? Vector3.Angle(dirMov, d) : 0f;
            if (jaEscolhido) return ang < anguloPassou;                    // ainda não passou do nó
            return ang < 75f;                                               // só nós à frente
        }

        NoCameraCinema Escolher(Vector3 p)
        {
            NoCameraCinema melhor = null; float md = float.MaxValue;
            foreach (var n in NoCameraCinema.Todos)
            {
                if (!Valido(n, p, false)) continue;
                var de = n.transform.position; var olho = p + Vector3.up * alturaOlhar;
                if (Physics.Linecast(de, olho, PipaVerse.Tri.MascaraCenario, QueryTriggerInteraction.Ignore)) continue;   // sem visão
                float d = (de - p).sqrMagnitude;
                if (d < md) { md = d; melhor = n; }
            }
            if (melhor != null && melhor != atual) giro = Quaternion.LookRotation((p + Vector3.up * alturaOlhar) - melhor.transform.position);
            return melhor;
        }

        void Mirar(NoCameraCinema n, Vector3 ponto, bool corte)
        {
            transform.position = n.transform.position;
            var alvoGiro = Quaternion.LookRotation(ponto - transform.position, Vector3.up);
            giro = corte ? alvoGiro : Quaternion.Slerp(giro, alvoGiro, 1f - Mathf.Exp(-suavizarGiro * Time.deltaTime));
            transform.rotation = giro;
            cam.fieldOfView = n.fov > 0f ? n.fov : fovBase;
        }

        void PassoSequencia()
        {
            if (idx >= sequencia.Count) { PararSequencia(); return; }
            var n = sequencia[idx];
            if (n == null) { idx++; tNo = 0f; return; }
            bool corte = tNo == 0f;
            Vector3 ponto = n.olharPara != null ? n.olharPara.position : alvoSeq != null ? alvoSeq.position + Vector3.up * alturaOlhar : n.transform.position + n.transform.forward;
            Mirar(n, ponto, corte);
            tNo += Time.deltaTime;
            if (tNo >= n.duracao) { idx++; tNo = 0f; }
        }
    }
}
