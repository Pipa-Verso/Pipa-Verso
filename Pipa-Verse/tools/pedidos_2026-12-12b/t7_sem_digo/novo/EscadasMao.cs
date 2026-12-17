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
    /// 01/12/2026 (vídeo da escada): W sobe e S desce sempre (Intencao.frente, sem a câmera); soltando a tecla o corpo termina
    /// o meio ciclo (mão e pé no degrau) antes de parar; descendo com Shift escorrega (bombeiro); entrada e saída pelo topo mais
    /// rápidas; embaixo a pose some em 0,2 s parada de frente para a escada antes de soltar (sem pernas dobrando nem giro).
    /// </summary>
    public class EscadaMaoControle : MonoBehaviour
    {
        const string CICLO = "pose_escada_mao_subir", RAPIDO = "pose_escada_mao_subir_rapido", SAIDA = "pose_escada_mao_sair_topo", DESCER = "pose_escada_mao_descer", ENTRADA = "pose_escada_mao_entrar_topo";
        /// <summary>01/12/2026: escorregar na escada (bombeiro), a fazer no Blender — mesmo referencial e mesmos ossos do ciclo. Enquanto
        /// não existir em Resources, segura um quadro da descida (mãos e pés no degrau).</summary>
        const string DESLIZAR = "pose_escada_mao_deslizar";
        // Shift subindo: subida acelerada APROVADA (08/10/2026), 0,6 s por ciclo, mesmos degraus por ciclo; troca misturada em 0,2 s
        // 29/10/2026 (Eduardo: "subir mais rápido"): ciclo normal 1,2 → 0,75 s e Shift 0,6 → 0,45 s. A pose e a altura do corpo saem
        // da MESMA fase (u do ciclo + 0,5 m por ciclo), então mãos e pés continuam nos degraus; só o relógio anda mais depressa.
        // 01/12/2026: descendo com Shift agora escorrega (antes acelerava a descida).
        const float T_CICLO_RAPIDO = 0.45f, MISTURA_T = 0.2f;
        // 01/12/2026 (vídeo: saída pelo topo 3,2 s sem poder interromper): 30 × 2,2 = 66 q/s (Shift na saída: mais 1,4×). A saída para no
        // quadro 120 (120–126 é pose parada): ~1,8 s, ~1,3 s com Shift. A entrada começa no quadro 12 (0–11 o corpo quase não sai do
        // lugar) e anda desde o 1º quadro, junto com o engate (antes esperava 0,5 s): ~1,7 s.
        const float FPS_TOPO = 30f * 2.2f, FATOR_SHIFT_TOPO = 1.4f, Q_FIM_SAIDA = 120f, Q_INI_ENTRADA = 12f, ENGATE_TOPO = 0.4f;
        // 01/12/2026: saída pelo topo só com "subir" seguro 0,2 s e 0,3 s depois de entrar na escada; 0,5 s sem engatar de novo depois de
        // soltar (o lugar em que a saída deixa o jogador na laje fica dentro da área do NoTopo: engatava de novo em seguida)
        const float T_SEGURAR_SAIDA = 0.2f, T_MIN_SAIDA = 0.3f, ESPERA_REENGATE = 0.5f;
        // 01/12/2026 escorregar: até 4 m/s (acelera 9 m/s²), freia perto do chão (1,5 m/s no pé), pose entra e sai em 0,15 s
        const float V_DESLIZAR = 4f, ACEL_DESLIZAR = 9f, V_DESLIZAR_CHAO = 1.5f, FREIO_DESLIZAR = 6f, MISTURA_DESLIZAR = 0.15f;
        // 01/12/2026: soltando no chão, a pose some em 0,2 s antes de devolver o controle
        const float T_SOLTAR = 0.2f;
        float mistura;
        const float T_CICLO = 0.75f, SOBE_CICLO = 0.5f, DL = 0.34f, QUADRIL_EM_PE = 0.745f, ENGATE = 0.35f, DEGRAU_TOPO_SAIDA = 7f;
        public static Intencao intencao;                  // última intenção do jogador (Jogo.PassoFixo)
        Jogador j; CharacterController cc;
        EscadaMaoDef e; Vector3 origem0; Quaternion rot; int ciclosAteSair;
        float fase, engate, qSaida, tEntrada; bool ativo, saindo, entrando, descendo;
        // engate suave (01/12/2026): a cápsula e o giro vão do jogador ao lugar da escada durante o engate (antes: giro de 180° num quadro)
        Vector3 posIni; float yawIni, yawAlvo; bool engatando;
        // saída pelo topo (01/12/2026)
        float tSobe, tLivre, fimT = -99f; bool esperaSoltarSobe;
        // escorregar (01/12/2026)
        bool deslizando; float vDesl, pesoDesl, tDesl; int deslizarOk = -1;
        // soltando no chão (01/12/2026)
        bool soltando; float tSoltar; Vector3 pesSoltarIni, pesSoltar;

        public bool Ativo => ativo;

        void Awake() { j = GetComponent<Jogador>(); cc = GetComponent<CharacterController>(); }

        void Update()
        {
            if (j == null || intencao == null) return;
            if (!ativo)
            {
                if (j.congelado || j.Escalando) return;
                if (Time.time - fimT < ESPERA_REENGATE) return;
                var def = EscadasMao.NoPe(j.Posicao, intencao.dir);
                if (def != null) { Comecar(def); return; }
                def = EscadasMao.NoTopo(j.Posicao, intencao.dir);
                if (def != null) ComecarTopo(def);
                return;
            }
            float dt = Time.deltaTime;
            if (soltando) { PassoSoltar(dt); return; }
            if (saindo) { PassoSaida(dt); return; }
            if (entrando) { PassoEntrada(dt); return; }
            engate = Mathf.MoveTowards(engate, 1f, dt / ENGATE);
            j.PesoCena = Mathf.SmoothStep(0f, 1f, engate);
            tLivre += dt;
            // W sobe, S desce, qualquer que seja a câmera (antes: direção da câmera contra a parede)
            float quer = engate < 1f ? 0f : Mathf.Clamp(intencao.frente, -1f, 1f);
            // entrou pelo topo ainda segurando W (andava para a borda): a subida só vale depois de soltar a tecla, senão saía de novo
            if (esperaSoltarSobe) { if (quer <= 0.3f) esperaSoltarSobe = false; else quer = 0f; }
            tSobe = quer > 0.3f ? tSobe + dt : 0f;
            float alvoRapido = quer > 0.3f && intencao.run ? 1f : 0f;
            mistura = Mathf.MoveTowards(mistura, alvoRapido, dt / MISTURA_T);
            // descendo com Shift: escorrega (bombeiro)
            bool querDeslizar = quer < -0.3f && intencao.run && fase > 0f;
            if (querDeslizar != deslizando) { deslizando = querDeslizar; vDesl = 0f; }
            pesoDesl = Mathf.MoveTowards(pesoDesl, deslizando ? 1f : 0f, dt / MISTURA_DESLIZAR);
            tDesl = pesoDesl > 0f ? tDesl + dt : 0f;
            if (deslizando)
            {
                vDesl = Mathf.MoveTowards(vDesl, V_DESLIZAR, ACEL_DESLIZAR * dt);
                vDesl = Mathf.Min(vDesl, V_DESLIZAR_CHAO + FREIO_DESLIZAR * fase * SOBE_CICLO);   // freia chegando no chão
                fase -= vDesl * dt / SOBE_CICLO; descendo = true;
            }
            else if (quer > 0.3f) { fase += dt / Mathf.Lerp(T_CICLO, T_CICLO_RAPIDO, mistura); descendo = false; }
            else if (quer < -0.3f) { fase -= dt / T_CICLO; descendo = true; }
            else
            {
                // soltou a tecla: o corpo termina o meio ciclo em que está (mão e pé chegando no degrau) e só então para
                // (antes congelava no meio do alcance)
                float m = fase * 2f;
                float alvo = (descendo ? Mathf.Floor(m + 1e-4f) : Mathf.Ceil(m - 1e-4f)) * 0.5f;
                fase = Mathf.MoveTowards(fase, alvo, dt / (descendo ? T_CICLO : Mathf.Lerp(T_CICLO, T_CICLO_RAPIDO, mistura)));
            }
            fase = Mathf.Clamp(fase, 0f, ciclosAteSair);
            if (fase <= 0f && quer < -0.3f) { Soltar(); return; }
            if (fase >= ciclosAteSair && quer > 0.3f && tSobe >= T_SEGURAR_SAIDA && tLivre >= T_MIN_SAIDA)
            {
                saindo = true; deslizando = false; pesoDesl = 0f; qSaida = 0f; PassoSaida(0f); return;
            }
            AplicarFase();
            SuavizarEngate();
        }

        /// <summary>Pose da fase atual (subida, descida ou escorregando, e a mistura delas) e a cápsula embaixo do quadril.</summary>
        void AplicarFase()
        {
            int c = Mathf.Min(Mathf.FloorToInt(fase), ciclosAteSair - 1); if (ciclosAteSair == 0) c = 0;
            float u = fase - c; if (fase >= ciclosAteSair) { c = ciclosAteSair; u = 0f; }
            if (pesoDesl >= 0.999f)
            {
                PoseDeslizar(out var cd, out var qd, out var od, out var pd);
                j.PoseCena(cd, qd, od, rot);
                j.transform.position = pd;
                return;
            }
            if (pesoDesl <= 0.001f)
            {
                // descendo: a descida aprovada (a subida de trás para frente, olhando para baixo) no mesmo ponto do ciclo
                if (descendo) Aplicar(DESCER, (1f - u) * (PoseCalculadaGenies.Quadros(DESCER) - 1), c);
                else AplicarSubida(u, c);
                return;
            }
            // entrando/saindo do escorregar: as duas poses, cada uma no seu referencial, misturadas em 0,15 s
            string clipe = descendo ? DESCER : CICLO;
            float q = (descendo ? 1f - u : u) * (PoseCalculadaGenies.Quadros(clipe) - 1);
            var o = origem0 + Vector3.up * (SOBE_CICLO * c);
            var h = PoseCalculadaGenies.QuadrilEm(clipe, q);
            var pc = o + rot * new Vector3(h.x, 0f, h.z) + Vector3.up * (h.y - QUADRIL_EM_PE);
            PoseDeslizar(out var cd2, out var qd2, out var od2, out var pd2);
            j.PoseCenaTransicao(cd2, qd2, od2, rot, clipe, q, 1f - pesoDesl, o, rot);
            j.transform.position = Vector3.Lerp(pc, pd2, pesoDesl);
        }

        /// <summary>
        /// Pose do escorregar: o clipe próprio (em loop a 30 q/s se tiver mais de 1 quadro) ou, sem ele, o quadro da descida com mãos e
        /// pés no degrau. O quadril acompanha a fase sem salto: chão do ciclo + 0,5 m por ciclo + quadril do ciclo no degrau.
        /// </summary>
        void PoseDeslizar(out string clipe, out float quadro, out Vector3 o, out Vector3 pes)
        {
            int qd = DeslizarValido() ? PoseCalculadaGenies.Quadros(DESLIZAR) : 0;
            int qDesc = PoseCalculadaGenies.Quadros(DESCER);
            if (qd > 0) { clipe = DESLIZAR; quadro = qd > 1 ? Mathf.Repeat(tDesl * 30f, qd - 1) : 0f; }
            else { clipe = DESCER; quadro = Mathf.Max(0, qDesc - 1); }
            float hRef = PoseCalculadaGenies.QuadrilEm(clipe, qd > 0 ? 0f : quadro).y;
            float hCiclo = PoseCalculadaGenies.QuadrilEm(DESCER, Mathf.Max(0, qDesc - 1)).y;   // quadril com mãos e pés no degrau (u = 0)
            o = origem0 + Vector3.up * (SOBE_CICLO * fase + hCiclo - hRef);
            var h = PoseCalculadaGenies.QuadrilEm(clipe, quadro);
            pes = o + rot * new Vector3(h.x, 0f, h.z) + Vector3.up * (h.y - QUADRIL_EM_PE);
        }

        [System.Serializable] class SoOssos { public string[] ossos; }
        /// <summary>O clipe do escorregar existe e tem os mesmos ossos da descida (a mistura das duas poses exige o mesmo esqueleto).</summary>
        bool DeslizarValido()
        {
            if (deslizarOk >= 0) return deslizarOk == 1;
            deslizarOk = 0;
            var a = Resources.Load<TextAsset>(DESLIZAR);
            var b = a != null ? Resources.Load<TextAsset>(DESCER) : null;
            if (a != null && b != null)
            {
                var oa = JsonUtility.FromJson<SoOssos>(a.text)?.ossos; var ob = JsonUtility.FromJson<SoOssos>(b.text)?.ossos;
                if (oa != null && ob != null && oa.Length == ob.Length) deslizarOk = 1;
                else Debug.LogWarning($"EscadaMao: {DESLIZAR} com ossos diferentes da descida; usando o quadro da descida");
            }
            return deslizarOk == 1;
        }

        /// <summary>Começa o engate: guarda onde o jogador está e para onde olha; a cápsula e o giro vão ao lugar da escada com o peso da pose.</summary>
        void IniciarEngate()
        {
            posIni = j.transform.position; yawIni = j.facing; yawAlvo = Tri.YawDe(-e.Normal); engate = 0f; engatando = true;
        }

        /// <summary>Durante o engate: cápsula e giro entre o lugar do jogador e o da escada (o corpo animado embaixo da pose vira aos poucos).</summary>
        void SuavizarEngate()
        {
            if (!engatando) return;
            float s = Mathf.SmoothStep(0f, 1f, engate);
            j.transform.position = Vector3.Lerp(posIni, j.transform.position, s);
            j.facing = engate >= 1f ? yawAlvo : Mathf.LerpAngle(yawIni * Mathf.Rad2Deg, yawAlvo * Mathf.Rad2Deg, s) * Mathf.Deg2Rad;
            j.transform.rotation = Tri.Rot(j.facing);
            if (engate >= 1f) engatando = false;
        }

        void Zerar()
        {
            engate = 0f; mistura = 0f; saindo = false; entrando = false; soltando = false; deslizando = false; ativo = true;
            vDesl = 0f; pesoDesl = 0f; tDesl = 0f; tSobe = 0f; tLivre = 0f; esperaSoltarSobe = false; qSaida = 0f;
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
            Zerar(); entrando = true; descendo = true; tEntrada = 0f; fase = ciclosAteSair;
            j.congelado = true; j.poseFixa = "idle"; j.PesoCena = 0f;
            if (cc != null) cc.enabled = false;
            // 01/12/2026: o giro de 180° (de frente para a borda → de costas) e a cápsula vão junto com o engate (antes: num quadro só)
            IniciarEngate();
            Aplicar(ENTRADA, Q_INI_ENTRADA, ciclosAteSair);
            SuavizarEngate();
        }

        void PassoEntrada(float dt)
        {
            engate = Mathf.MoveTowards(engate, 1f, dt / ENGATE_TOPO);
            j.PesoCena = Mathf.SmoothStep(0f, 1f, engate);
            tEntrada += dt;      // 01/12/2026: anda desde o 1º quadro, junto com o engate
            int q = PoseCalculadaGenies.Quadros(ENTRADA);
            float quadro = Mathf.Min(Q_INI_ENTRADA + tEntrada * FPS_TOPO, q - 1);
            Aplicar(ENTRADA, quadro, ciclosAteSair);
            SuavizarEngate();
            if (quadro >= q - 1)
            {
                // agora está na escada, pronto para descer; ainda segurando W (andava para a borda) não sai de volta até soltar
                entrando = false; fase = ciclosAteSair; descendo = true;
                tLivre = 0f; tSobe = 0f; esperaSoltarSobe = intencao != null && intencao.frente > 0.3f;
            }
        }

        void Comecar(EscadaMaoDef def)
        {
            // degrau do pé no começo (degrau 1 do ciclo): par contado da laje, para que depois de um número inteiro de
            // ciclos as mãos estejam no último degrau exatamente como no começo da saída aprovada
            if (!Preparar(def)) return;
            Zerar(); fase = 0f; descendo = false;
            j.congelado = true; j.poseFixa = "idle"; j.PesoCena = 0f;
            if (cc != null) cc.enabled = false;
            IniciarEngate();
            Aplicar(CICLO, 0f, 0);
            SuavizarEngate();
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
            float qFim = Mathf.Min(Q_FIM_SAIDA, q - 1);              // 120–126 é pose parada
            qSaida += dt * FPS_TOPO * (intencao != null && intencao.run ? FATOR_SHIFT_TOPO : 1f);
            float quadro = Mathf.Min(qSaida, qFim);
            Aplicar(SAIDA, quadro, ciclosAteSair);
            if (quadro >= qFim)
            {
                // em pé na laje: a cápsula fica embaixo do quadril, no piso da laje
                var o = origem0 + Vector3.up * (SOBE_CICLO * ciclosAteSair);
                var h = PoseCalculadaGenies.QuadrilEm(SAIDA, qFim);
                var pes = o + rot * new Vector3(h.x, 0f, h.z); pes.y = e.topo + 0.02f;
                Terminar(pes);
            }
        }

        /// <summary>
        /// 01/12/2026 (vídeo: ao soltar embaixo as pernas dobravam até a cabeça 1–3 quadros e o corpo girava 180° num tranco): a última
        /// pose fica parada de frente para a escada, a cápsula vai ao chão (0,25 m para trás, ainda olhando para a parede) e a pose some
        /// em 0,2 s sobre o "idle" ali; só então devolve o controle, com o peso da pose já em 0 (o fade do FimPoseCena não faz nada).
        /// </summary>
        void Soltar()
        {
            soltando = true; tSoltar = 0f; deslizando = false; engatando = false;
            pesSoltarIni = j.transform.position;
            var h = PoseCalculadaGenies.QuadrilEm(CICLO, 0f);
            pesSoltar = origem0 + rot * new Vector3(0f, 0f, h.z - 0.25f); pesSoltar.y = e.chao + 0.02f;
        }

        void PassoSoltar(float dt)
        {
            tSoltar += dt;
            float k = Mathf.Clamp01(tSoltar / T_SOLTAR), s = Mathf.SmoothStep(0f, 1f, k);
            j.PesoCena = 1f - s;
            j.transform.position = Vector3.Lerp(pesSoltarIni, pesSoltar, s);
            j.transform.rotation = Tri.Rot(j.facing);
            if (k >= 1f) { j.PesoCena = 0f; Terminar(pesSoltar); }
        }

        void Terminar(Vector3 pes)
        {
            ativo = false; saindo = false; entrando = false; soltando = false; deslizando = false; engatando = false; pesoDesl = 0f;
            if (cc != null) cc.enabled = true;
            j.Teleportar(pes);
            j.FimPoseCena(); j.PesoCena = 1f;
            j.poseFixa = null; j.congelado = false;
            fimT = Time.time;
        }
    }
}
