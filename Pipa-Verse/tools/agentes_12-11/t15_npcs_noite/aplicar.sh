#!/bin/bash
# t15: aplica (fora do Play) — RecolherNoite.cs + AjustesNoitePopulacao.cs + Resources/noite_populacao.json + edição mínima no Missao.cs
cd "D:/Pipa Verse/Pipa-Verse/tools"
T=agentes_12-11/t15_npcs_noite; S=../PipaVerse-Unity63/Assets/PipaVerse/Scripts; M=$S/Demo/Missao.cs
r=$(bash rs.sh so_play.cs 50); [[ "$r" == *"play=False"* && "$r" == *"compilando=False"* ]] || { echo "NAO: $r"; exit 1; }
mkdir agentes_12-11/travas/Missao.cs || { echo "Missao.cs travado por outro"; exit 1; }
cp $M $T/Missao_base.cs; cp $M $T/antes/Missao.cs; cp $T/Missao_base.cs $T/Missao.cs
( cd $T && python - <<'PY'
import io
p='Missao.cs'; s=io.open(p,encoding='utf-8').read()
def rep(a,b):
    global s
    assert s.count(a)==1, a[:70]
    s=s.replace(a,b)
rep("""            bool recolher = GTA4.ChuvaPopulacao.EmpinadoresRecolhem, seco = GTA4.ChuvaPopulacao.Seco;
            foreach (var e in praca_)
            {
                if (e.go == null) continue;
                switch (e.chuva)""","""            bool recolherChuva = GTA4.ChuvaPopulacao.EmpinadoresRecolhem, secoChuva = GTA4.ChuvaPopulacao.Seco;
            foreach (var e in praca_)
            {
                if (e.go == null) continue;
                // 12/11/2026 (t15, Eduardo: "ficou de noite, essa galera tem que ir pra casa, ficar um ou dois só"): à noite a mesma
                // saída da chuva, mas para casa — RecolherNoite diz quem vai (1–2 ficam por lugar) pela hora do jogo
                bool noite = RecolherNoite.VaiParaCasa(e.go, e.posto, e.grupo);
                bool recolher = recolherChuva || noite, seco = secoChuva && !noite;
                switch (e.chuva)""")
rep("""                        Vector3 ab = default, olhar = default;
                        e.chuvaAbrigo = e.movel.agente != null""","""                        Vector3 ab = default, olhar = default;
                        if (noite && !recolherChuva)                     // t15: vai andando até a porta de casa e entra
                        {
                            e.chuvaAbrigo = e.movel.agente != null && e.movel.agente.enabled && e.movel.agente.isOnNavMesh && RecolherNoite.Porta(e.go.transform.position, out ab);
                            if (e.chuvaAbrigo) { var ec = e; e.movel.Ir(ab, RecolherNoite.VelocidadeAndar, () => { ec.go.SetActive(false); ec.chuva = 3; }); }
                            else e.p.Tocar("idle_peso", 0.3f);
                            e.chuva = 2;
                            break;
                        }
                        e.chuvaAbrigo = e.movel.agente != null""")
rep("""                        else if (!e.chuvaAbrigo && GTA4.VistaCamera.Escondido(e.go.transform.position, 25f)) { e.go.SetActive(false); e.chuva = 3; }""",
"""                        else if ((!e.chuvaAbrigo || noite) && GTA4.VistaCamera.Escondido(e.go.transform.position, 25f)) { e.go.SetActive(false); e.chuva = 3; }""")
io.open(p,'w',encoding='utf-8',newline='').write(s)
PY
) || { rmdir agentes_12-11/travas/Missao.cs; echo "patch falhou"; exit 1; }
r=$(bash rs.sh so_play.cs 50); [[ "$r" == *"play=False"* ]] || { rmdir agentes_12-11/travas/Missao.cs; echo "entrou em Play"; exit 1; }
cp $T/Missao.cs $M; cp $T/RecolherNoite.cs $T/AjustesNoitePopulacao.cs $S/Mundo/; cp $T/noite_populacao.json $S/../Resources/
rmdir agentes_12-11/travas/Missao.cs
wc -c < "$LOCALAPPDATA/Unity/Editor/Editor.log" > $T/log_ini.txt
echo APLICADO $(date)
