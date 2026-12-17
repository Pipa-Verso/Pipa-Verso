# Item 5 v2 (29/10): troca SO o corpo do piloto automatico (ja aplicado pela v1) por: lado guardado como angulo horizontal + termo integral.
import sys, io, os
p = os.path.join(sys.argv[1], "Pipa.cs")
s = io.open(p, encoding="utf-8", newline="").read()
def sub(velho, novo):
    global s
    velho = velho.replace("\n", "\r\n"); novo = novo.replace("\n", "\r\n")
    if s.count(velho) != 1: print("ancora:", velho[:80]); sys.exit(1)
    s = s.replace(velho, novo)
sub("""        /// <summary>Lado que o piloto segura: direção da linha (mão → pipa) quando o último comando terminou.</summary>
        Vector3 alvoAuto;
""", """        /// <summary>Lado que o piloto segura: rumo horizontal da linha (mão → pipa, graus em volta do eixo Y) quando o último comando
        /// terminou. Só o lado: a altura fica a do vento (bico para cima = no alto da janela).</summary>
        float alvoAuto = float.NaN;
        /// <summary>Erro lateral acumulado (m·s): tira o erro fixo do arrasto, que sempre puxa a pipa para o meio da janela do vento.</summary>
        float integAuto;
        const float AUTO_INT = 0.35f, AUTO_INT_MAX = 12f;
""")
sub("""            alvoAuto = (position - hand).normalized;   // item 5: o piloto começa segurando a pipa a favor do vento
""", """            alvoAuto = float.NaN; integAuto = 0f;   // item 5: o piloto começa segurando o lado em que a pipa sobe
""")
i = s.index("        void PilotoAutomatico(")
j = s.index("        }\r\n", s.index("velocity += side * ((voltar - lateral)", i)) + len("        }\r\n")
s = s[:i] + """        void PilotoAutomatico(float dt, ControlesPipa controls, bool baixando)
        {
            var agora = position - anchor;
            if (agora.sqrMagnitude < 1e-4f) return;
            float rumo = Mathf.Atan2(agora.x, agora.z) * Mathf.Rad2Deg;
            segurandoAuto = automatico && state == EstadoPipa.Voando && !baixando && !controls.pull && !controls.release && !emCorte
                && !assistActive && Mathf.Abs(controls.steer) < 0.05f && giroSoltar < 0.05f;
            if (!segurandoAuto || float.IsNaN(alvoAuto)) { alvoAuto = rumo; integAuto = 0f; return; }
            // erro lateral (m) no plano da pipa: + = o ponto pedido está para o lado do bico positivo (heading > 0 leva a pipa para +side)
            var alvo = anchor + Quaternion.AngleAxis(Mathf.DeltaAngle(rumo, alvoAuto), Vector3.up) * agora;
            float erro = Vector3.Dot(alvo - position, side);
            integAuto = Mathf.Clamp(integAuto + erro * dt, -AUTO_INT_MAX, AUTO_INT_MAX);
            float lateral = Vector3.Dot(velocity, side);
            float bicoAlvo = Mathf.Clamp(erro * AUTO_BICO - lateral * AUTO_AMORT, -AUTO_BICO_MAX, AUTO_BICO_MAX);
            heading += Tri.Wrap(bicoAlvo - heading) * Mathf.Min(1f, dt * AUTO_RESPOSTA);
            float voltar = Mathf.Clamp(erro * 1.2f + integAuto * AUTO_INT, -AUTO_VEL, AUTO_VEL);
            velocity += side * ((voltar - lateral) * (1f - Mathf.Exp(-AUTO_SEGURA * dt)));
        }
""".replace("\n", "\r\n") + s[j:]
io.open(p, "w", encoding="utf-8", newline="").write(s)
print("ok v2")
