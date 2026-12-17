# Aplica os grupos (09/10/2026): copia GrupoNpc.cs e acrescenta o necessário em NavegacaoNpc e AgendaNpc. Só com o Unity PARADO.
import shutil
B = r'D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Scripts/Mundo/'
shutil.copy(r'D:/Pipa Verse/Pipa-Verse/tools/grupos/GrupoNpc.cs', B + 'GrupoNpc.cs')


def editar(arq, pares):
    p = B + arq; raw = open(p, 'rb').read(); bom = raw.startswith(b'\xef\xbb\xbf'); s = raw.decode('utf-8-sig')
    crlf = '\r\n' in s; s = s.replace('\r\n', '\n')
    for a, b in pares:
        assert a in s, (arq, a[:70]); s = s.replace(a, b, 1)
    if crlf: s = s.replace('\n', '\r\n')
    open(p, 'w', encoding='utf-8-sig' if bom else 'utf-8', newline='').write(s)


editar('NavegacaoNpc.cs', [
    ("""        public Vector3 Velocidade => ag != null && ag.enabled ? ag.velocity : Vector3.zero;""",
     """        public Vector3 Velocidade => ag != null && ag.enabled ? ag.velocity : Vector3.zero;

        // ---------------- grupo (GrupoNpc, 09/10/2026)
        bool esperaGrupo;
        /// <summary>Velocidade de caminhada da ficha/rota (m/s).</summary>
        public float VelocidadeBase { get; private set; }
        /// <summary>Muda a velocidade de caminhada (grupo anda mais devagar; o acompanhante acerta o passo).</summary>
        public void DefinirVelocidade(float v) { velocidade = v; if (ag != null && ag.enabled && fuga == null) ag.speed = v; }
        /// <summary>O líder espera o acompanhante (parado, sem mexer na pausa de conversa da VidaNpc).</summary>
        public void Esperar(bool v)
        {
            if (esperaGrupo == v) return;
            esperaGrupo = v;
            if (!v && ag != null && ag.enabled && ag.isOnNavMesh && !pausado && espera <= 0f) ag.isStopped = false;
        }
        public bool Esperando => esperaGrupo;
        /// <summary>Para onde virar quando parado (acompanhante olha a mesma vitrine / o amigo sentado).</summary>
        public float? OlharParado;"""),
    ("""            rota = pontos; velocidade = vel;""", """            rota = pontos; velocidade = vel; VelocidadeBase = vel;"""),
    ("""            if (espera > 0f)
            {""", """            if (esperaGrupo && !destino.HasValue)
            {
                ag.isStopped = true;
                if (p != null) p.Tocar(info != null && !string.IsNullOrEmpty(info.espera) ? info.espera : "idle_peso", 0.4f);
                m.Reposicionar(transform.position, yaw);
                return;
            }
            if (espera > 0f)
            {"""),
    ("""                    ag.isStopped = true;
                    if (p != null && !AgendaAnima) p.Tocar(info != null && !string.IsNullOrEmpty(info.espera) ? info.espera : "idle_peso", 0.4f);
                    m.Reposicionar(transform.position, yaw);
                    return;""", """                    ag.isStopped = true;
                    if (p != null && !AgendaAnima) p.Tocar(info != null && !string.IsNullOrEmpty(info.espera) ? info.espera : "idle_peso", 0.4f);
                    if (OlharParado.HasValue) { yaw = Mathf.LerpAngle(yaw * Mathf.Rad2Deg, OlharParado.Value * Mathf.Rad2Deg, 1f - Mathf.Exp(-dt * 4f)) * Mathf.Deg2Rad; transform.rotation = Tri.Rot(yaw); }
                    m.Reposicionar(transform.position, yaw);
                    return;"""),
])

editar('AgendaNpc.cs', [
    ("""        public bool Ocupada => fase == Fase.Fazendo;""", """        public bool Ocupada => fase == Fase.Fazendo;
        /// <summary>Dentro de casa (GrupoNpc: o amigo entra junto).</summary>
        public bool Escondido => fase == Fase.Fazendo && atv == Atividade.Casa;
        public bool Sentado => fase == Fase.Fazendo && atv == Atividade.Sentar;
        public Vector3? PosicaoLugar => lugar != null ? lugar.chegada : (Vector3?)null;
        /// <summary>Pode virar acompanhante agora (não está sentado/dentro de casa).</summary>
        public bool PodeAgrupar => !(fase == Fase.Fazendo && (atv == Atividade.Sentar || atv == Atividade.Casa)) && !(fase == Fase.Indo && atv == Atividade.Casa);

        /// <summary>Vira acompanhante de um grupo: solta o lugar reservado e para a própria agenda (o GrupoNpc conduz).</summary>
        public void SoltarParaGrupo()
        {
            Liberar(); gestos?.Parar();
            if (nav != null) { nav.AgendaAnima = false; nav.IrPara(null); }
            if (vida != null) vida.olharPadrao = null;
            enabled = false;
        }"""),
])
print('ok')
