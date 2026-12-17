# P01 23/11/2026 (4ª parte, medida no Play): pouso sem entrar no chão e nose/tail fora da parede curva.
#  - no topo da funbox (9–10 m/s) o skate sai no ar e, no quadro do pouso, o shape ainda inclinado da subida entrava até 64 mm
#    no topo; descendo a escada da plataforma, 177 mm no piso. O pouso só era visto no quadro seguinte.
#  - na rampa de transição o baixo do shape só era conferido entre os eixos; o nose/tail (com o kick) entra na curva apertada.
# Ensaio: python aplicar_pouso.py <pasta_com_Skate_e_RampaSuperficie> <pasta_antes>
import sys, shutil, datetime, os
S = r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\Assets\PipaVerse\Scripts"
A = r"D:\Pipa Verse\Pipa-Verse\tools\pedidos_2026-11-23\p01_skate_rampa\antes"
if len(sys.argv) > 2: S, A = sys.argv[1], sys.argv[2]
H = datetime.datetime.now().strftime("%Y-%m-%d_%H%M")

def editar(nome, trocas):
    F = os.path.join(S, nome)
    t = open(F, encoding="utf-8", newline="").read()
    shutil.copy(F, os.path.join(A, nome.replace(".cs", "_" + H + "_pouso.cs")))
    for velho, novo in trocas:
        velho = velho.replace("\n", "\r\n"); novo = novo.replace("\n", "\r\n")
        n = t.count(velho)
        if n != 1: sys.exit(f"ERRO {nome}: trecho aparece {n}x: {velho[:90]!r}")
        t = t.replace(velho, novo)
    open(F, "w", encoding="utf-8", newline="").write(t)
    print("ok", nome)

editar("Skate.cs", [(
'''            else desl = Tri.Frente(yaw) * v * dt + Vector3.up * vyMedia * dt;
            if (!chao && grindArmado != null) desl += AjudaGrind(g) * dt;                       // 19/10: mira do grind no ar''',
'''            else desl = Tri.Frente(yaw) * v * dt + Vector3.up * vyMedia * dt;
            // P01 23/11: pouso NO quadro em que o shape chega ao chão: se neste passo de queda as rodas alcançam (ou passariam) o
            // chão, assenta nele agora com o caimento dele. Antes o pouso só era visto no quadro seguinte e, neste, o shape ainda
            // inclinado entrava no chão (64 mm no topo da funbox a 10 m/s; 177 mm descendo a escada da plataforma).
            if (!chao && vyMedia <= 0f && grindArmado == null)
            {
                var destP = transform.position + desl;
                if (board.NoChao(destP - Vector3.up * board.AlturaShape, Tri.Rot(yaw), out var ncP, out var rcP, out var nP) >= 1 && nP.y > 0.5f)
                {
                    var pP = ncP - nP * board.AlturaOrigem; var sobP = destP - nP * board.AlturaShape;
                    float yP = pP.y - (nP.x * (sobP.x - pP.x) + nP.z * (sobP.z - pP.z)) / nP.y;
                    if (yP >= sobP.y - 0.002f && yP - sobP.y < 0.3f) { desl = new Vector3(sobP.x, yP, sobP.z) + nP * board.AlturaShape - transform.position; rotSolo = rcP; normalSolo = nP; }
                }
            }
            if (!chao && grindArmado != null) desl += AjudaGrind(g) * dt;                       // 19/10: mira do grind no ar''')])

editar("RampaSuperficie.cs", [(
'''                float L2 = zFrente - zTras, sobe = 0f;
                for (int k = 1; k <= 7; k++)
                {
                    var q = baseP + f * (zTras + L2 * k / 8f) + up * baixoTabua;''',
'''                float L2 = zFrente - zTras, sobe = 0f;
                // P01 23/11: também o nose e o tail (até 20 cm além dos eixos, com o kick de 20° depois de 5 cm além do eixo)
                for (int k = -4; k <= 12; k++)
                {
                    float z = zTras + L2 * k / 8f, alem = Mathf.Max(0f, Mathf.Max(zTras - z, z - zFrente) - 0.05f);
                    var q = baseP + f * z + up * (baixoTabua + alem * 0.364f);''')])
