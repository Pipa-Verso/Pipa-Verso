using System.Collections.Generic;
using UnityEngine;

namespace PipaVerse
{
    /// <summary>Escada de agarrar (vertical, presa na parede, acaba rente à laje). Gerada por EscadasMaoPlanejar.</summary>
    [System.Serializable]
    public class EscadaMaoDef
    {
        public int id, grupo, degraus;
        public string predio, mureta;
        public float px, pz, nx, nz, topo, chao, passo, afasta, meia_largura;
        public Vector3 Normal => new Vector3(nx, 0f, nz);
        public Vector3 Pe => new Vector3(px, 0f, pz);
        /// <summary>Degrau m contado da laje para baixo (m = 1 é o último, 25 cm abaixo do piso da laje).</summary>
        public float AlturaDegrau(int m) => topo - passo * m;
    }

    public static class EscadasMao
    {
        [System.Serializable] class Lista { public EscadaMaoDef[] escadas; }
        static List<EscadaMaoDef> todas;
        public static List<EscadaMaoDef> Todas
        {
            get
            {
                if (todas != null) return todas;
                todas = new List<EscadaMaoDef>();
                var ta = Resources.Load<TextAsset>("escadas_mao");
                if (ta != null) { var l = JsonUtility.FromJson<Lista>(ta.text); if (l?.escadas != null) todas.AddRange(l.escadas); }
                return todas;
            }
        }

        /// <summary>Escada cujo topo está aqui: em pé na laje, no vão da escada, andando para a borda.</summary>
        public static EscadaMaoDef NoTopo(Vector3 pes, Vector3 dir)
        {
            if (dir.sqrMagnitude < 0.04f) return null;
            var d = new Vector3(dir.x, 0f, dir.z).normalized;
            foreach (var e in Todas)
            {
                if (Mathf.Abs(pes.y - e.topo) > 0.3f) continue;
                var n = e.Normal; var alvo = e.Pe - n * 0.40f;
                var r = new Vector3(pes.x - alvo.x, 0f, pes.z - alvo.z);
                if (Mathf.Abs(Vector3.Dot(r, n)) > 0.40f) continue;
                if (Mathf.Abs(Vector3.Dot(r, new Vector3(n.z, 0f, -n.x))) > 0.35f) continue;
                if (Vector3.Dot(d, n) < 0.6f) continue;
                return e;
            }
            return null;
        }

        /// <summary>Escada cujo pé está aqui (0,6 m na frente da parede, no chão dela) e o jogador anda para a parede.</summary>
        public static EscadaMaoDef NoPe(Vector3 pes, Vector3 dir)
        {
            if (dir.sqrMagnitude < 0.04f) return null;
            var d = new Vector3(dir.x, 0f, dir.z).normalized;
            foreach (var e in Todas)
            {
                if (Mathf.Abs(pes.y - e.chao) > 0.45f) continue;
                var n = e.Normal; var alvo = e.Pe + n * 0.55f;
                var r = new Vector3(pes.x - alvo.x, 0f, pes.z - alvo.z);
                if (Mathf.Abs(Vector3.Dot(r, n)) > 0.45f) continue;
                if (Mathf.Abs(Vector3.Dot(r, new Vector3(n.z, 0f, -n.x))) > 0.35f) continue;
                if (Vector3.Dot(d, -n) < 0.6f) continue;
                return e;
            }
            return null;
        }
    }

    /// <summary>
    /// Sobe a escada de agarrar com as animações aprovadas no Blender (01/10/2026): ciclo "pose_escada_mao_subir"
    /// (1,2 s por ciclo, sobe 2 degraus = 0,5 m; mão direita + pé esquerdo, depois mão esquerda + pé direito) e a saída
    /// "pose_escada_mao_sair_topo" (mãos na laje, joelho na borda, pé direito na laje, levanta). O referencial das duas é o
    /// mesmo: origem no chão do ciclo, 0,34 m atrás do plano dos degraus, frente = para a parede.
    /// Engata no pé da escada andando para a parede; sobe enquanto segura para a frente; solta = fica parado agarrado;
    /// para trás = desce com a descida aprovada (pose_escada_mao_descer) até o chão. No vão da laje, andando para a borda,
    /// entra pelo topo (pose_escada_mao_entrar_topo, a saída aprovada ao contrário) e então desce.
    /// </summary>
    public class EscadaMaoControle : MonoBehaviour
    {
        const string CICLO = "pose_escada_mao_subir", RAPIDO = "pose_escada_mao_subir_rapido", SAIDA = "pose_escada_mao_sair_topo", DESCER = "pose_escada_mao_descer", ENTRADA = "pose_escada_mao_entrar_topo";
        // Shift subindo: subida acelerada APROVADA (08/10/2026), 0,6 s por ciclo, mesmos degraus por ciclo; troca misturada em 0,2 s
        // 29/10/2026 (Eduardo: "subir mais rápido"): ciclo normal 1,2 → 0,75 s e Shift 0,6 → 0,45 s. A pose e a altura do corpo saem
        // da MESMA fase (u do ciclo + 0,5 m por ciclo), então mãos e pés continuam nos degraus; só o relógio anda mais depressa.
        // A descida usa os mesmos tempos (Shift também acelera a descida). Saída/entrada pelo topo tocam a 1,3× (39 q/s).
        const float T_CICLO_RAPIDO = 0.45f, MISTURA_T = 0.2f, FPS_TOPO = 30f * 1.3f;
        float mistura, misturaDesce;
        const float T_CICLO = 0.75f, SOBE_CICLO = 0.5f, DL = 0.34f, QUADRIL_EM_PE = 0.745f, ENGATE = 0.35f, DEGRAU_TOPO_SAIDA = 7f;
        public static Intencao intencao;                  // última intenção do jogador (Jogo.PassoFixo)
        Jogador j; CharacterController cc;
        EscadaMaoDef e; Vector3 origem0; Quaternion rot; int ciclosAteSair;
        float fase, engate, tSaida = -1f, tEntrada; bool ativo, saindo, entrando, descendo;

        public bool Ativo => ativo;

        void Awake() { j = GetComponent<Jogador>(); cc = GetComponent<CharacterController>(); }

        void Update()
        {
            if (j == null || intencao == null) return;
            if (!ativo)
            {
                if (j.congelado || j.Escalando) return;
                var def = EscadasMao.NoPe(j.Posicao, intencao.dir);
                if (def != null) { Comecar(def); return; }
                def = EscadasMao.NoTopo(j.Posicao, intencao.dir);
                if (def != null) ComecarTopo(def);
                return;
            }
            float dt = Time.deltaTime;
            if (saindo) { PassoSaida(dt); return; }
            if (entrando) { PassoEntrada(dt); return; }
            engate = Mathf.MoveTowards(engate, 1f, dt / ENGATE);
            j.PesoCena = Mathf.SmoothStep(0f, 1f, engate);
            var dir = new Vector3(intencao.dir.x, 0f, intencao.dir.z);
            float quer = engate < 1f ? 0f : Vector3.Dot(dir, -e.Normal);
            float alvoRapido = quer > 0.3f && intencao.run ? 1f : 0f;
            mistura = Mathf.MoveTowards(mistura, alvoRapido, dt / MISTURA_T);
            misturaDesce = Mathf.MoveTowards(misturaDesce, quer < -0.3f && intencao.run ? 1f : 0f, dt / MISTURA_T);
            if (quer > 0.3f) { fase += dt / Mathf.Lerp(T_CICLO, T_CICLO_RAPIDO, mistura); descendo = false; }
            else if (quer < -0.3f) { fase -= dt / Mathf.Lerp(T_CICLO, T_CICLO_RAPIDO, misturaDesce); descendo = true; }
            fase = Mathf.Clamp(fase, 0f, ciclosAteSair);
            if (fase <= 0f && quer < -0.3f) { Soltar(); return; }
            if (fase >= ciclosAteSair && quer > 0.3f) { saindo = true; tSaida = 0f; PassoSaida(0f); return; }
            int c = Mathf.Min(Mathf.FloorToInt(fase), ciclosAteSair - 1); if (ciclosAteSair == 0) c = 0;
            float u = fase - c; if (fase >= ciclosAteSair) { c = ciclosAteSair; u = 0f; }
            // descendo: a descida aprovada (a subida de trás para frente, olhando para baixo) no mesmo ponto do ciclo
            if (descendo) Aplicar(DESCER, (1f - u) * (PoseCalculadaGenies.Quadros(DESCER) - 1), c);
            else AplicarSubida(u, c);
        }

        /// <summary>Prepara a escada: degrau do pé no começo (par contado da laje) e quantos ciclos até o topo.</summary>
        bool Preparar(EscadaMaoDef def)
        {
            e = def;
            int m1 = e.degraus % 2 == 0 ? e.degraus : e.degraus - 1;
            while (m1 > 6 && e.AlturaDegrau(m1) < e.chao + 0.12f) m1 -= 2;
            if (m1 < 6) return false;
            ciclosAteSair = (m1 - 6) / 2;
            var n = e.Normal; rot = Quaternion.LookRotation(-n, Vector3.up);
            origem0 = e.Pe + n * (e.afasta + DL); origem0.y = e.AlturaDegrau(m1) - e.passo;
            return true;
        }

        /// <summary>Entra pela laje: em pé de costas para a borda (o corpo vira aos poucos), abaixa e desce para a escada.</summary>
        void ComecarTopo(EscadaMaoDef def)
        {
            if (!Preparar(def)) return;
            engate = 0f; mistura = 0f; misturaDesce = 0f; saindo = false; entrando = true; descendo = true; tEntrada = 0f; ativo = true; fase = ciclosAteSair;
            j.congelado = true; j.poseFixa = "idle"; j.PesoCena = 0f;
            if (cc != null) cc.enabled = false;
            j.facing = Tri.YawDe(-e.Normal); j.transform.rotation = Tri.Rot(j.facing);
            Aplicar(ENTRADA, 0f, ciclosAteSair);
        }

        void PassoEntrada(float dt)
        {
            engate = Mathf.MoveTowards(engate, 1f, dt / 0.5f);
            j.PesoCena = Mathf.SmoothStep(0f, 1f, engate);
            if (engate >= 1f) tEntrada += dt;
            int q = PoseCalculadaGenies.Quadros(ENTRADA);
            float quadro = Mathf.Min(tEntrada * FPS_TOPO, q - 1);
            Aplicar(ENTRADA, quadro, ciclosAteSair);
            if (quadro >= q - 1) { entrando = false; fase = ciclosAteSair; }     // agora está na escada, pronto para descer
        }

        void Comecar(EscadaMaoDef def)
        {
            // degrau do pé no começo (degrau 1 do ciclo): par contado da laje, para que depois de um número inteiro de
            // ciclos as mãos estejam no último degrau exatamente como no começo da saída aprovada
            if (!Preparar(def)) return;
            var n = e.Normal;
            fase = 0f; engate = 0f; mistura = 0f; misturaDesce = 0f; saindo = false; entrando = false; descendo = false; ativo = true;
            j.congelado = true; j.poseFixa = "idle"; j.PesoCena = 0f;
            j.facing = Tri.YawDe(-n); j.transform.rotation = Tri.Rot(j.facing);
            if (cc != null) cc.enabled = false;
            Aplicar(CICLO, 0f, 0);
        }

        /// <summary>Pose no Genies e a cápsula acompanhando o quadril (a câmera segue o corpo).</summary>
        void Aplicar(string clipe, float quadro, int ciclos)
        {
            var o = origem0 + Vector3.up * (SOBE_CICLO * ciclos);
            j.PoseCena(clipe, quadro, o, rot);
            var h = PoseCalculadaGenies.QuadrilEm(clipe, quadro);
            var pes = o + rot * new Vector3(h.x, 0f, h.z) + Vector3.up * (h.y - QUADRIL_EM_PE);
            j.transform.position = pes;
        }

        /// <summary>Subida: normal, acelerada (Shift) ou a mistura das duas no mesmo ponto do ciclo (os degraus de mão e pé coincidem).</summary>
        void AplicarSubida(float u, int ciclos)
        {
            float qN = u * (PoseCalculadaGenies.Quadros(CICLO) - 1), qR = u * (PoseCalculadaGenies.Quadros(RAPIDO) - 1);
            if (mistura <= 0.001f || PoseCalculadaGenies.Quadros(RAPIDO) == 0) { Aplicar(CICLO, qN, ciclos); return; }
            if (mistura >= 0.999f) { Aplicar(RAPIDO, qR, ciclos); return; }
            var o = origem0 + Vector3.up * (SOBE_CICLO * ciclos);
            j.PoseCenaTransicao(RAPIDO, qR, o, rot, CICLO, qN, 1f - mistura);
            var h = Vector3.Lerp(PoseCalculadaGenies.QuadrilEm(CICLO, qN), PoseCalculadaGenies.QuadrilEm(RAPIDO, qR), mistura);
            j.transform.position = o + rot * new Vector3(h.x, 0f, h.z) + Vector3.up * (h.y - QUADRIL_EM_PE);
        }

        void PassoSaida(float dt)
        {
            int q = PoseCalculadaGenies.Quadros(SAIDA);
            tSaida += dt;
            float quadro = Mathf.Min(tSaida * FPS_TOPO, q - 1);
            Aplicar(SAIDA, quadro, ciclosAteSair);
            if (quadro >= q - 1)
            {
                // em pé na laje: a cápsula fica embaixo do quadril, no piso da laje
                var o = origem0 + Vector3.up * (SOBE_CICLO * ciclosAteSair);
                var h = PoseCalculadaGenies.QuadrilEm(SAIDA, q - 1);
                var pes = o + rot * new Vector3(h.x, 0f, h.z); pes.y = e.topo + 0.02f;
                Terminar(pes);
            }
        }

        void Soltar()
        {
            var o = origem0; var h = PoseCalculadaGenies.QuadrilEm(CICLO, 0f);
            var pes = o + rot * new Vector3(0f, 0f, h.z - 0.25f); pes.y = e.chao + 0.02f;
            Terminar(pes);
        }

        void Terminar(Vector3 pes)
        {
            ativo = false; saindo = false; entrando = false;
            if (cc != null) cc.enabled = true;
            j.Teleportar(pes);
            j.FimPoseCena(); j.PesoCena = 1f;
            j.poseFixa = null; j.congelado = false;
        }
    }
}
