# P01 25/11/2026 00:1x — V8c (bike), depois do aplicar_v8.py e do aplicar_v8b_apoio.py. Causa isolada pelo CSV da V3:
#  (a) plataforma −x W8, a bike sobe no degrau depois de 14 s contra a face (−6,1 mm, Front Wheel, arfagem −27°):
#      CSV v3_bike_plataforma_degraus_xn_W_8_lado: em cada investida a bike para em s −0,486 (B1) e é empurrada para trás (s −0,99, v 0);
#      na última (26,535–26,696 s) ela fica PARADA encostada 6 quadros, sem o recuo, e a 26,726 arranca DO ENCOSTO: v 0,17 → 1,54 m/s e passa
#      de s −0,486 a +0,085 (0,57 m para dentro do degrau de 0,56 m). Causa: a B1 (Pedalar.cs:635–638) usa SphereCast, que NÃO devolve o
#      que já toca a esfera no início (distância 0 → descartada por "h.distance <= 0f"); parada encostada, a face fica de fora e o passo
#      passa. A V8 (raio da roda) não muda isso: o contato no início continua com distância 0. Correção: um raio do centro da roda na
#      direção do passo (alcance R + passo); se acha parede (normal.y < 0,6), o passo fica limitado a (distância − R − 5 mm), mesmo
#      encostada. Conta: encostada (folga g ≈ 0–8 mm) → passo permitido = g − 5 mm ≤ 3 mm → não atravessa; nunca avança mais que a folga.
#  (c) bowl −x, roda enterrada −1,0 mm (t=14,26 s 14,07, Back Wheel, rolagem 5,8°, no chão, fora da rampa): a proteção "roda nunca dentro"
#      de 23/11 (Pedalar.cs:995–1000) confere as rodas com a rotação SEM a inclinação (rotCaimento) e só sobe a partir de 0,5 mm; a bike
#      inclinada 5,8° sobre o chão curvo do fundo do bowl fica 1,0 mm dentro. Correção: a mesma folga de 2 mm da V6b (sobe se a folga é
#      < 1,5 mm e deixa 2 mm). Conta: −1,0 + 2,0 → +1,0 mm (fora da malha; ≤ 10 mm do critério de flutuar).
import sys, shutil, datetime, os
S = r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\Assets\PipaVerse\Scripts"
A = r"D:\Pipa Verse\Pipa-Verse\tools\pedidos_2026-11-23\p01_skate_rampa\antes"
if len(sys.argv) > 2: S, A = sys.argv[1], sys.argv[2]
F = os.path.join(S, "Pedalar.cs"); t = open(F, encoding="utf-8", newline="").read()
shutil.copy(F, os.path.join(A, "Pedalar_" + datetime.datetime.now().strftime("%Y-%m-%d_%H%M") + "_v8c.cs"))
nl = "\r\n" if "\r\n" in t else "\n"
trocas = [
 ("                if (menor < dist) { deslH = deslH / dist * Mathf.Max(0f, menor - 0.005f); frenteBateu = true; bateu = true; bateuNormal = hf.normal; bateuPonto = hf.point; }",
  "                // P01 V8c: encostada (contato já no início do SphereCast = distância 0, descartado acima), o raio do centro da roda acha a face" + nl +
  "                if (Physics.Raycast(cF, deslH / dist, out var hc, Bicicleta.RAIO_RODA + dist + 0.01f, Tri.MascaraCenario, QueryTriggerInteraction.Ignore) && hc.normal.y < 0.6f" + nl +
  "                    && hc.collider.GetComponentInParent<Bicicleta>() == null && hc.collider.GetComponentInParent<Jogador>() == null && hc.distance - Bicicleta.RAIO_RODA < menor) { menor = hc.distance - Bicicleta.RAIO_RODA; hf = hc; }" + nl +
  "                if (menor < dist) { deslH = deslH / dist * Mathf.Max(0f, menor - 0.005f); frenteBateu = true; bateu = true; bateuNormal = hf.normal; bateuPonto = hf.point; }"),
 ("                if (piorB < -0.0005f && piorB > -0.08f) noChao += uB * (-piorB + 0.0005f);",
  "                if (piorB < 0.0015f && piorB > -0.08f) noChao += uB * (-piorB + 0.002f);           // P01 V8c: folga de 2 mm (a bike inclinada no chão curvo do bowl ficava 1,0 mm dentro)"),
]
for a, b in trocas:
    if t.count(a) != 1: sys.exit(f"ERRO Pedalar.cs: {t.count(a)}x {a[:80]!r}")
    t = t.replace(a, b)
open(F, "w", encoding="utf-8", newline="").write(t); print("ok Pedalar.cs (v8c)")
