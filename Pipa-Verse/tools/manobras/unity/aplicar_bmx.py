"""18/10/2026: liga as 22 manobras BMX aprovadas no jogo (ordem do Eduardo).

Copia Scripts/ManobraBmx.cs e Resources/BMX/* para Assets e faz as trocas abaixo em Pedalar.cs, Bicicleta.cs,
JogoManobras.cs e Bicicletaria.cs. Cada trecho tem de aparecer UMA vez. Backup: Backups/<nome>_antes_bmx_manobras_1810.cs.
Uso: python aplicar_bmx.py [--conferir]
"""
import os, shutil, sys

sys.stdout.reconfigure(encoding='utf-8')
AQUI = os.path.dirname(os.path.abspath(__file__))
UNITY = os.path.join(AQUI, '..', '..', '..', 'PipaVerse-Unity63')
SCRIPTS = os.path.join(UNITY, 'Assets', 'PipaVerse', 'Scripts')
CONFERIR = '--conferir' in sys.argv

TROCAS = {
    'Bicicleta.cs': [
        ('''        readonly List<Peca> pedivela = new List<Peca>(), pedais = new List<Peca>(), rodas = new List<Peca>();''',
         '''        readonly List<Peca> pedivela = new List<Peca>(), pedais = new List<Peca>(), rodas = new List<Peca>();
        /// <summary>18/10/2026: as peças pelo nome (manobras que giram guidão, garfo e roda da frente) e as mexidas agora.</summary>
        readonly Dictionary<string, Peca> porNome = new Dictionary<string, Peca>();
        readonly HashSet<Peca> mexidas = new HashSet<Peca>();'''),
        ('''                p.centro = r != null ? transform.InverseTransformPoint(r.bounds.center) : t.localPosition;''',
         '''                p.centro = r != null ? transform.InverseTransformPoint(r.bounds.center) : t.localPosition;
                if (!porNome.ContainsKey(t.name)) porNome[t.name] = p;'''),
        ('''        /// <summary>Montar: sem colisor (o jogador vai em cima).''',
         '''        /// <summary>Peça pelo nome numa posição/rotação local (manobras BMX); volta ao repouso com <see cref="PecasNoRepouso"/>.</summary>
        public void PorPeca(string nome, Vector3 pos, Quaternion rot)
        {
            if (!porNome.TryGetValue(nome, out var p)) return;
            p.t.localPosition = pos; p.t.localRotation = rot; mexidas.Add(p);
        }

        /// <summary>Só a roda da frente num ângulo (rad) diferente da de trás.</summary>
        public void GirarRodaFrente(float roda)
        {
            var qr = Quaternion.AngleAxis(roda * Mathf.Rad2Deg, Vector3.right);
            foreach (var p in rodas) if (p.t.name.Contains("Front")) p.t.localRotation = qr * p.rot;
        }

        /// <summary>Peças mexidas pela manobra de volta ao repouso (pedivela, pedais e rodas o <see cref="Girar(float, float)"/> já repõe).</summary>
        public void PecasNoRepouso()
        {
            foreach (var p in mexidas) { p.t.localPosition = p.pos; p.t.localRotation = p.rot; }
            mexidas.Clear();
        }

        /// <summary>Montar: sem colisor (o jogador vai em cima).'''),
    ],
    'Pedalar.cs': [
        ('''        [System.NonSerialized] public bool empinar;''',
         '''        [System.NonSerialized] public bool empinar;
        /// <summary>
        /// 18/10/2026 — MANOBRAS BMX APROVADAS (22, <see cref="ManobraBmx"/>): a de laço (manual, track stand, empinar andando…)
        /// vale enquanto a tecla da vaga estiver segurada — o Jogo liga a cada quadro; as de uma vez (barspin, 180, backflip…)
        /// pelo <see cref="PedirManobra"/>. A bike e o corpo tocam o clipe juntos, no chão de verdade, e misturam com o pedalar
        /// na entrada e na saída. Com o clipe do empinar andando, o C/Ctrl empina pedalando.
        /// </summary>
        [System.NonSerialized] public string manobraSegurada;
        /// <summary>Testes automáticos: manobra de laço segurada (vale no lugar da tecla).</summary>
        public static string ManobraSeguradaTeste;
        /// <summary>Pede uma manobra de uma vez: começa se der (andando, no chão, fora do pulo).</summary>
        public void PedirManobra(string id) => manobraPedida = id;
        string manobraPedida, poseSaiMan; ManobraBmx.Clipe man; float qMan, tMan, thetaMan, saiMan, qSaiMan;
        Vector3 posSaiBike; Quaternion rotSaiBike = Quaternion.identity;
        const string WHEELIE = "wheelie_andando";
        /// <summary>Quadros de mistura com o pedalar na entrada e na saída; ré do fakie (m/s).</summary>
        const float MISTURA_MAN = 6f, VEL_FAKIE = 2f;
        /// <summary>Manobras que não pedem velocidade para começar.</summary>
        static readonly System.Collections.Generic.HashSet<string> SEM_VELOCIDADE = new System.Collections.Generic.HashSet<string> { "track_stand", "fakie", "half_cab" };
        /// <summary>Manobra em andamento (id do clipe) e quanto já foi (0..1; laço = 1).</summary>
        public string ManobraAtual => man?.id;
        public float ProgressoManobra => man == null ? 0f : man.laco ? 1f : Mathf.Clamp01(qMan / (man.quadros - 1));'''),
        ('''            pulando = false; noAr = false; decolou = false; empina = 0f; vLadoAr = Vector3.zero; hopMeioFio = false; saiPulo = 0f;''',
         '''            pulando = false; noAr = false; decolou = false; empina = 0f; vLadoAr = Vector3.zero; hopMeioFio = false; saiPulo = 0f;
            man = null; manobraPedida = null; saiMan = 0f;'''),
        ('''            b.Montar(false);
''',
         '''            b.Montar(false);
            man = null; saiMan = 0f; b.PecasNoRepouso();
'''),
        ('''            bool quer = pular || PularTeste; pular = false; PularTeste = false;
            bool podePular = !pulando && !descendo &&''',
         '''            bool quer = pular || PularTeste; pular = false; PularTeste = false;
            Manobra(dt, descendo, ref fr, ref ld);
            if (man != null) quer = false;
            bool podePular = man == null && !pulando && !descendo &&'''),
        ('''            bool querEmpinar = (EmpinarTeste ?? empinar) && !pulando''',
         '''            bool querEmpinar = (EmpinarTeste ?? empinar) && man == null && ManobraBmx.De(WHEELIE) == null && !pulando'''),
        ('''            v = Mathf.MoveTowards(v, alvo, taxa * dt);''',
         '''            float vAntes = v;
            v = Mathf.MoveTowards(v, alvo, taxa * dt);
            if (man != null && man.id != WHEELIE)
            {
                if (man.id == "track_stand" || man.id == "endo") v = Mathf.MoveTowards(vAntes, 0f, freia * dt);
                else if (man.id == "fakie") v = Mathf.MoveTowards(vAntes, -VEL_FAKIE, acelera * dt);
                else if (man.laco) v = Mathf.MoveTowards(vAntes, 0f, solta * 0.5f * dt);   // manual e cia.: vai perdendo devagar
                else v = vAntes;                                                          // de uma vez: a velocidade da entrada
            }'''),
        ('''            if (parado > 0f && quieto) theta = Mathf.MoveTowards(theta, AlvoTheta(), Mathf.PI * 1.5f * dt);''',
         '''            if (parado > 0f && quieto) theta = Mathf.MoveTowards(theta, AlvoTheta(), Mathf.PI * 1.5f * dt);
            if (man != null) { theta = man.Theta(qMan); parado = 0f; semPedalar = 0f; }   // o pedivela é o do clipe'''),
        ('''        /// <summary>Em pé ao lado esquerdo da bike: onde o corpo está no quadro 0 do montar.</summary>''',
         '''        /// <summary>Começa, anda e termina a manobra BMX deste quadro (pode zerar as teclas: no ar não pedala nem vira).</summary>
        void Manobra(float dt, bool descendo, ref float fr, ref float ld)
        {
            string pedida = manobraPedida; manobraPedida = null;
            string seg = ManobraSeguradaTeste ?? manobraSegurada ?? ((EmpinarTeste ?? empinar) && ManobraBmx.De(WHEELIE) != null ? WHEELIE : null);
            saiMan = Mathf.MoveTowards(saiMan, 0f, dt * 30f / MISTURA_MAN);
            if (man == null)
            {
                string id = pedida ?? seg;
                var c = ManobraBmx.De(id);
                if (c == null || descendo || pulando || empina > 0.001f || !cc.isGrounded) return;
                if (c.laco && seg != id) return;                                                // laço só segurando
                if (!SEM_VELOCIDADE.Contains(id) && Mathf.Abs(v) <= PULO_VEL_MIN) return;
                man = c; qMan = 0f; tMan = 0f; thetaMan = theta; saiPulo = 0f; saiMan = 0f;
            }
            tMan += dt; qMan += man.fps * dt;
            bool fim = man.laco ? seg != man.id || (!SEM_VELOCIDADE.Contains(man.id) && Mathf.Abs(v) < 0.8f) : qMan >= man.quadros - 1;
            if (fim) { TerminarManobra(); return; }
            if (man.id == WHEELIE) ld *= 0.5f;                 // empina pedalando: W vale, vira pela metade
            else if (man.laco) { fr = 0f; ld *= 0.5f; }
            else { fr = 0f; ld = 0f; }
        }

        /// <summary>Fim da manobra: o pedivela segue do quadro final; nas de 180° a bike fica virada e segue de ré (fakie).</summary>
        void TerminarManobra()
        {
            float qFim = man.Q(qMan);
            theta = man.Theta(qFim);
            var frente0 = Tri.Frente(yaw);
            var frente1 = Tri.Rot(yaw) * (man.Rot(qFim) * Vector3.forward); frente1.y = 0f;
            bool virou = frente1.sqrMagnitude > 0.01f && Vector3.Angle(frente0, frente1) > 30f;
            if (virou) { yaw = Tri.YawDe(frente1.normalized); if (Vector3.Dot(frente0, frente1) < 0f) v = -v; }   // mesma direção no mundo
            poseSaiMan = man.pose; qSaiMan = qFim; posSaiBike = man.Pos(qFim); rotSaiBike = man.Rot(qFim);
            saiMan = virou ? 0f : 1f;                           // virada: o referencial mudou, a mistura giraria o corpo
            man = null; bike.PecasNoRepouso();
        }

        /// <summary>Em pé ao lado esquerdo da bike: onde o corpo está no quadro 0 do montar.</summary>'''),
        ('''            var noChao = bike.NoChao(transform.position, rotCorpo, out var rotCaimento);
''',
         '''            var noChao = bike.NoChao(transform.position, rotCorpo, out var rotCaimento);
            if (man != null)
            {
                // manobra BMX: bike e corpo no referencial do clipe, no chão de verdade embaixo das rodas
                float qM = man.Q(qMan);
                var refPos = noChao - (rotCaimento * Vector3.forward) * man.Avanco(qM);
                float ent = Mathf.Clamp01(tMan * 30f / MISTURA_MAN), se = Mathf.SmoothStep(0f, 1f, ent);
                // entrada: a bike sai da pose do pedalar (no chão, reta) para a do clipe junto com o corpo (o empinar começa a 21°)
                bike.transform.SetPositionAndRotation(Vector3.Lerp(noChao, refPos + rotCaimento * man.Pos(qM), se), Quaternion.Slerp(rotCaimento, rotCaimento * man.Rot(qM), se));
                float thM = man.Theta(qM);
                if (ent < 1f) thM = Mathf.LerpAngle(thetaMan * Mathf.Rad2Deg, thM * Mathf.Rad2Deg, ent) * Mathf.Deg2Rad;
                bike.Girar(thM, roda);
                man.Pecas(qM, bike);
                string pedM = sprint > 0.5f ? SPRINT : emPe > 0.5f ? RAPIDO : DEVAGAR;
                float qPedM = Mathf.Repeat(thetaMan / (2f * Mathf.PI) * 36f, 36f);
                if (ent < 1f) j.PoseCenaTransicao(man.pose, qM, refPos, rotCaimento, pedM, qPedM, 1f - ent);
                else j.PoseCena(man.pose, qM, refPos, rotCaimento);
                return;
            }
'''),
        ('''            float e = Mathf.SmoothStep(0f, 1f, emPe);
''',
         '''            float e = Mathf.SmoothStep(0f, 1f, emPe);
            if (saiMan > 0.001f && !string.IsNullOrEmpty(poseSaiMan))
            {
                // saída da manobra: a bike e o corpo voltam ao pedalar (ou ao parado) em poucos quadros
                float sm = Mathf.SmoothStep(0f, 1f, saiMan);
                bike.transform.SetPositionAndRotation(Vector3.Lerp(noChao, noChao + rotCaimento * posSaiBike, sm), Quaternion.Slerp(rotBike, rotCaimento * rotSaiBike, sm));
                bike.Girar(theta, roda);
                if (p > 0.5f) j.PoseCenaTransicao(PARADO, qPar, noChao, rotCaimento, poseSaiMan, qSaiMan, saiMan);
                else j.PoseCenaTransicao(e >= 0.5f ? RAPIDO : DEVAGAR, q, noChao, rotPedal, poseSaiMan, qSaiMan, saiMan);
                return;
            }
'''),
    ],
    'JogoManobras.cs': [
        ('''            modo == "bike" ? Bike.Executaveis.Contains(id) :''',
         '''            modo == "bike" ? Bike.Executaveis.Contains(id) || ManobraBmx.De(ManobraBmx.IdClipe(id)) != null :'''),
        ('''                if (escolhendoManobra) FecharEscolhaManobra();
                barraManobras.Andamento(-1, 0f);
                return;''',
         '''                if (escolhendoManobra) FecharEscolhaManobra();
                barraManobras.Andamento(-1, 0f);
                if (pedalar != null) pedalar.manobraSegurada = null;
                return;'''),
        ('''            if (modo != "skate")
                for (int i = 0; i < TeclasVagas.Length; i++)
                    if (entrada.TeclaPressionada(TeclasVagas[i])) FazerManobra(i);''',
         '''            string segurada = null;
            if (modo != "skate")
                for (int i = 0; i < TeclasVagas.Length; i++)
                {
                    // bike, manobra de laço (manual, track stand, empinar…): vale enquanto a tecla estiver segurada (18/10/2026)
                    if (modo == "bike" && i < vagas.Count && LacoBmx(vagas[i])) { if (entrada.Tecla(TeclasVagas[i])) segurada = ManobraBmx.IdClipe(vagas[i]); continue; }
                    if (entrada.TeclaPressionada(TeclasVagas[i])) FazerManobra(i);
                }
            if (pedalar != null) pedalar.manobraSegurada = modo == "bike" ? segurada : null;'''),
        ('''            else if (modo == "bike" && pedalar.empinar) barraManobras.Andamento(vagas.IndexOf("wheelie"), 1f);''',
         '''            else if (modo == "bike" && pedalar.ManobraAtual != null) barraManobras.Andamento(VagaBmx(vagas, pedalar.ManobraAtual), pedalar.ProgressoManobra);
            else if (modo == "bike" && pedalar.empinar) barraManobras.Andamento(vagas.IndexOf("wheelie"), 1f);'''),
        ('''        /// <summary>Puxando a linha agora:''',
         '''        /// <summary>Manobra BMX de laço (vale enquanto segura a tecla).</summary>
        static bool LacoBmx(string id) { var c = ManobraBmx.De(ManobraBmx.IdClipe(id)); return c != null && c.laco; }

        /// <summary>Vaga da manobra BMX em andamento (id do clipe), -1 se não está nas vagas.</summary>
        static int VagaBmx(List<string> vagas, string clipe)
        {
            for (int i = 0; i < vagas.Count; i++) if (!string.IsNullOrEmpty(vagas[i]) && ManobraBmx.IdClipe(vagas[i]) == clipe) return i;
            return -1;
        }

        /// <summary>Puxando a linha agora:'''),
        ('''            if (!Executavel(modo, id)) { hud.Toast($"{m?.nome}: animação em produção. Por enquanto fica na vaga.", "neutro", 2.4f); return; }''',
         '''            if (!Executavel(modo, id)) { hud.Toast($"{m?.nome}: animação em produção. Por enquanto fica na vaga.", "neutro", 2.4f); return; }
            if (modo == "bike")
            {
                var c = ManobraBmx.De(ManobraBmx.IdClipe(id));
                if (c == null) return;
                if (c.laco) { hud.Toast($"{m.nome}: segure a tecla {vaga + 1}.", "neutro", 1.8f); return; }
                if (pedalar.ManobraAtual == null) pedalar.PedirManobra(c.id);
                return;
            }'''),
    ],
    'Historia/Bicicletaria.cs': [
        ('''        public static readonly HashSet<string> Executaveis = new HashSet<string> { "wheelie" };''',
         '''        /// <summary>18/10/2026: as 22 com animação aprovada no Blender e tocando no jogo (Resources/BMX, <see cref="PipaVerse.ManobraBmx"/>).</summary>
        public static readonly HashSet<string> Executaveis = new HashSet<string>
        {
            "wheelie", "manual", "fakie", "track_stand", "endo", "peg_wheelie", "hop_180", "half_cab", "one_hander", "one_footer",
            "hop_360", "hop_barspin", "nose_manual", "no_footer", "seat_grab", "tabletop", "double_barspin", "truckdriver", "backflip",
            "superman_seat_grab", "hang_five", "hitchhiker",
        };'''),
    ],
}


def main():
    erros = []
    novos = {}
    for nome, trocas in TROCAS.items():
        p = os.path.join(SCRIPTS, nome)
        s = open(p, encoding='utf-8', newline='').read()
        nl = '\r\n' if '\r\n' in s else '\n'
        for a, b in trocas:
            a2, b2 = a.replace('\n', nl), b.replace('\n', nl)
            n = s.count(a2)
            if n != 1:
                erros.append(f'{nome}: trecho aparece {n}x: {a.splitlines()[0][:90]}')
                continue
            s = s.replace(a2, b2)
        novos[nome] = s
    if erros:
        print('\n'.join(erros)); sys.exit(1)
    if CONFERIR:
        print('conferido: todas as trocas aparecem 1x'); return
    os.makedirs(os.path.join(UNITY, 'Backups'), exist_ok=True)
    for nome, s in novos.items():
        p = os.path.join(SCRIPTS, nome)
        shutil.copy2(p, os.path.join(UNITY, 'Backups', os.path.basename(nome)[:-3] + '_antes_bmx_manobras_1810.cs'))
        open(p, 'w', encoding='utf-8', newline='').write(s)
    shutil.copy2(os.path.join(AQUI, 'Scripts', 'ManobraBmx.cs'), os.path.join(SCRIPTS, 'ManobraBmx.cs'))
    org = os.path.join(AQUI, 'Resources', 'BMX'); dst = os.path.join(UNITY, 'Assets', 'PipaVerse', 'Resources', 'BMX')
    os.makedirs(dst, exist_ok=True)
    n = 0
    for f in os.listdir(org):
        if f.endswith('.json'): shutil.copy2(os.path.join(org, f), os.path.join(dst, f)); n += 1
    print(f'aplicado: {len(novos)} scripts, ManobraBmx.cs, {n} json em Resources/BMX')


if __name__ == '__main__':
    main()
