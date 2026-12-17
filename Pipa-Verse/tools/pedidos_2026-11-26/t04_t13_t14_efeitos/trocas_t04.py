# -*- coding: utf-8 -*-
# T04 (26/11/2026) — só prédio e casa projetam sombra. Importado por trocas.py (acrescenta em TROCAS/NOVOS).
# (executado dentro de trocas.py: S, T e NOVOS vêm de lá)

OFF = "UnityEngine.Rendering.ShadowCastingMode.Off"
ON = "UnityEngine.Rendering.ShadowCastingMode.On"
NOVOS[S + "Mundo/SombraConstrucao.cs"] = "SombraConstrucao.cs"   # critério + varredura de todas as cenas e do que nasce depois

# --- pontos que LIGAVAM a sombra em coisa que não é prédio/casa -> Off
T(S + "Avatar/AderecosNpc.cs", "            r.shadowCastingMode = " + ON + ";\n            r.enabled = RendererVisivel();",
  "            r.shadowCastingMode = " + OFF + ";   // T04 (26/11): só prédio/casa projeta sombra\n            r.enabled = RendererVisivel();")
AJ = S + "Avatar/AvatarJogador.cs"
T(AJ, "            foreach (var r in Raiz.GetComponentsInChildren<Renderer>(true))\n                r.shadowCastingMode = " + ON + ";\n            if (montado != null) montado.Remontado += AoRemontar;",
  "            foreach (var r in Raiz.GetComponentsInChildren<Renderer>(true))\n                r.shadowCastingMode = " + OFF + ";   // T04 (26/11): o jogador não projeta sombra\n            if (montado != null) montado.Remontado += AoRemontar;")
T(AJ, "                r.shadowCastingMode = " + ON + ";\n                if (!visivel) r.enabled = false;",
  "                r.shadowCastingMode = " + OFF + ";   // T04 (26/11)\n                if (!visivel) r.enabled = false;")
# cabeça escondida (1ª pessoa): era ShadowsOnly (sem desenho, com sombra). Sem sombra no avatar, esconder = não desenhar.
T(AJ, "                for (int i = 0; i < cabecaOculta.Count; i++) if (cabecaOculta[i] != null) cabecaOculta[i].shadowCastingMode = sombraAntes[i];",
  "                for (int i = 0; i < cabecaOculta.Count; i++) if (cabecaOculta[i] != null) cabecaOculta[i].forceRenderingOff = false;   // T04 (26/11)")
T(AJ, "                if (r == null || r.shadowCastingMode == UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly) continue;",
  "                if (r == null || r.forceRenderingOff) continue;   // T04: já escondido por outro sistema — não é meu para devolver")
T(AJ, "                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly;\n",
  "                r.forceRenderingOff = true;   // T04 (26/11): era ShadowsOnly (cabeça sem desenho mas com sombra)\n")
CM = S + "CarretelNaMao.cs"
T(CM, "                foreach (var r in g.GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode = " + ON + ";",
  "                foreach (var r in g.GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode = " + OFF + ";   // T04 (26/11)")
T(CM, "                foreach (var r in manivela.GetComponentsInChildren<Renderer>())\n                    r.shadowCastingMode = " + ON + ";",
  "                foreach (var r in manivela.GetComponentsInChildren<Renderer>())\n                    r.shadowCastingMode = " + OFF + ";   // T04 (26/11)")
T(S + "Demo/Cachorro.cs", "            foreach (var r in inst.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = " + ON + ";",
  "            foreach (var r in inst.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = " + OFF + ";   // T04 (26/11)")
T(S + "Demo/CapaBarbeiroGravada.cs", "            mr.shadowCastingMode = " + ON + ";",
  "            mr.shadowCastingMode = " + OFF + ";   // T04 (26/11)")
T(S + "Demo/RoupasGenies.cs", "                smr.shadowCastingMode = " + ON + ";",
  "                smr.shadowCastingMode = " + OFF + ";   // T04 (26/11)")
T(S + "Demo/Vestuario.cs", "                r.shadowCastingMode = " + ON + ";\n                foreach (var c in r.GetComponents<Collider>()) Object.Destroy(c);",
  "                r.shadowCastingMode = " + OFF + ";   // T04 (26/11)\n                foreach (var c in r.GetComponents<Collider>()) Object.Destroy(c);")
T(S + "FlorestaReelo.cs", "                            shadowCastingMode = somb ? ShadowCastingMode.On : ShadowCastingMode.Off,",
  "                            shadowCastingMode = ShadowCastingMode.Off,   // T04 (26/11): árvore não projeta sombra (era somb ? On : Off)")
T(S + "GTA4/Mundo/InstaladorPlacas.cs", "                    r.shadowCastingMode = " + ON + ";",
  "                    r.shadowCastingMode = " + OFF + ";   // T04 (26/11): placa não projeta sombra")
T(S + "Jogo.cs", "            foreach (var r in go.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = " + ON + ";\n            return go;",
  "            foreach (var r in go.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = " + OFF + ";   // T04 (26/11)\n            return go;")
JD = S + "JogoDemo.cs"
T(JD, "            foreach (var r in inst.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = " + ON + ";\n            p.Reconfigurar(",
  "            foreach (var r in inst.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = " + OFF + ";   // T04 (26/11)\n            p.Reconfigurar(")
TP = S + "JogoTrabalhoPipa.cs"
T(TP, "                                r.shadowCastingMode = " + ON + ";\n                                // 28/10:",
  "                                r.shadowCastingMode = " + OFF + ";   // T04 (26/11)\n                                // 28/10:")
T(TP, "mr.sharedMaterials = mr0.sharedMaterials; mr.shadowCastingMode = " + ON + ";",
  "mr.sharedMaterials = mr0.sharedMaterials; mr.shadowCastingMode = " + OFF + ";   // T04 (26/11)")
T(S + "Mundo/GestosNpc.cs", "{ r.shadowCastingMode = " + ON + "; }", "{ r.shadowCastingMode = " + OFF + "; }   // T04 (26/11)")
T(S + "Mundo/LodPersonagens.cs", "                var modo = nv == 0 ? " + ON + " : " + OFF + ";",
  "                var modo = " + OFF + ";   // T04 (26/11): gente não projeta sombra em nenhum nível (era On no nível 0)")
T(S + "Mundo/MultidaoCidade.cs", "shadowCastingMode = lt.sombra ? ShadowCastingMode.On : ShadowCastingMode.Off, receiveShadows = true,",
  "shadowCastingMode = ShadowCastingMode.Off, receiveShadows = true,   // T04 (26/11): era lt.sombra ? On : Off")
T(S + "Mundo/PlantasInstanciadas.cs", "                    shadowCastingMode = sombra ? ShadowCastingMode.On : ShadowCastingMode.Off,",
  "                    shadowCastingMode = ShadowCastingMode.Off,   // T04 (26/11): planta não projeta sombra")
T(S + "Mundo/VegetacaoChao.cs", "                shadowCastingMode = sombra ? ShadowCastingMode.On : ShadowCastingMode.Off,",
  "                shadowCastingMode = ShadowCastingMode.Off,   // T04 (26/11): vegetação não projeta sombra")
T(S + "Objetos.cs", "            foreach (var r in modelo.GetComponentsInChildren<Renderer>())\n                r.shadowCastingMode = " + ON + ";",
  "            foreach (var r in modelo.GetComponentsInChildren<Renderer>())\n                r.shadowCastingMode = " + OFF + ";   // T04 (26/11)")
T(S + "Personagem.cs", "                r.shadowCastingMode = on ? " + ON + " : " + OFF + ";",
  "                r.shadowCastingMode = " + OFF + ";   // T04 (26/11): personagem nunca projeta sombra (era on ? On : Off)")
T(S + "ReuPipa.cs", "            rPedra.shadowCastingMode = " + ON + ";", "            rPedra.shadowCastingMode = " + OFF + ";   // T04 (26/11)")
T(S + "VarredorPraca.cs", "            mr.shadowCastingMode = " + ON + ";\n        }", "            mr.shadowCastingMode = " + OFF + ";   // T04 (26/11)\n        }")
RV = S + "RevisaoVisual.cs"
T(RV, "            r.sharedMaterial = MaterialPedra();\n            r.shadowCastingMode = ShadowCastingMode.On;",
  "            r.sharedMaterial = MaterialPedra();\n            r.shadowCastingMode = ShadowCastingMode.Off;   // T04 (26/11)")
T(RV, "            rend.shadowCastingMode = ShadowCastingMode.On;", "            rend.shadowCastingMode = ShadowCastingMode.Off;   // T04 (26/11)")

# --- regra de cenário: nunca devolver On a quem não é prédio/casa (a varredura de SombraConstrucao desliga o resto)
T(JD, "            foreach (var r in l) if (r != null) r.shadowCastingMode = ShadowCastingMode.On;",
  "            // T04 (26/11): só prédio/casa volta a projetar; o resto fica Off para sempre (Mundo.SombraConstrucao)\n"
  "            foreach (var r in l) if (r != null && Mundo.SombraConstrucao.EhConstrucao(r)) r.shadowCastingMode = ShadowCastingMode.On;")
SS = S + "Mundo/StreamingSetores.cs"
T(SS, "                foreach (var r in c.semSombra) if (r != null) r.shadowCastingMode = " + ON + ";",
  "                // T04 (26/11): só prédio/casa volta a projetar; o resto fica Off para sempre (SombraConstrucao)\n"
  "                foreach (var r in c.semSombra) if (r != null && SombraConstrucao.EhConstrucao(r)) r.shadowCastingMode = " + ON + ";")
