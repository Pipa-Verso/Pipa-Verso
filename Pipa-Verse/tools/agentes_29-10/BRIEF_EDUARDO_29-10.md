# 11 ajustes do Eduardo (29/10/2026) — regras comuns a todos os agentes

Projeto: `D:\Pipa Verse\Pipa-Verse` · Unity 6000.3.25f1 em `PipaVerse-Unity63` · scripts em `Assets/PipaVerse/Scripts` · cena `Assets/PipaVerse/Cenas/ReeloCity.unity`.
Responda SEMPRE em pt-BR. Leia antes: `tools/AGENTES_REGRAS_20-10.md` (rs.sh, so_play.cs, prints, Play) e as memórias relevantes em
`C:\Users\Usuário\.claude\projects\C--Users-Usu-rio-Documents-Pipa-Verse\memory\` (MEMORY.md é o índice).

## Os 11 itens (cada agente faz SÓ o seu)
1. Texto das fotografias no quarto ("Fotografias de crianças numa laje...") → trocar por: "Lembra na outra temporada de pipas, foi dahora." / "Veja essa foto que tiramos, lembra mano?"
2. Início (quarto do Prólogo): instrução para quem joga pela 1ª vez — qual tecla/botão avança o enredo (PC: tecla; mobile: toque/botão).
3. Escolha "1 Dar um abraço nele" (Você reconhece o Digo na hora) → trocar por "O Digo é firmeza, claro que conheço".
4. Missão "O cachorro pegou o mandado! Vai atrás dele!" → marcar o cachorro no mapa/minimapa para o jogador saber onde ir.
5. Vídeo `C:\Users\Usuário\Desktop\WhatsApp Video 2026-10-29 at 10.31.31.mp4`: deixar a pipa voando no automático, e quando o jogador clicar ela vai para o lado que ele quer.
6. Linha da pipa (a ciano, grossa) → mais fina.
7. Subir a escada de agarrar mais rápido.
8. Noite muito escura → aumentar a luz dos postes para o chão embaixo ficar claro.
9. Ao cortar uma pipa: a pipa cortada fica com a rabiola embolada na linha do adversário que ganhou o Rélo, e o jogador consegue aparar (pegar); e ao cortar toca um som tipo "plim".
10. Mais bicicletas disponíveis na esquina (Reelo Bikes).
11. Opção para o jogador escolher modo dia / noite (hoje fica muito tempo escuro).

Arquivos compartilhados: 1/2/3/4 mexem em textos/diálogo da história; 5/6/9 mexem na pipa (Pipa.cs e afins); 8/11 mexem em iluminação/CicloDiaNoite.
Outros agentes podem estar editando o MESMO arquivo ao mesmo tempo.

## LEIS
- Editar .cs numa cópia em `tools/agentes_29-10/<item>/` (guarde também `antes/` com o original). Para aplicar no Assets: RELEIA o arquivo atual do Assets
  na hora (outro agente pode ter mudado), aplique SÓ o seu trecho por cima dele (nunca sobrescreva com cópia velha) e copie com comando condicional:
  `r=$(bash rs.sh so_play.cs 50); [[ "$r" == *"play=False"* && "$r" == *"compilando=False"* ]] || exit 1; cp ...`
  Depois `bash rs.sh estado.cs 50` e conferir 0 `error CS` no Editor.log; se quebrou, desfaça na hora.
- NUNCA gravar em Assets / Refresh / mexer na cena com o Unity em Play (o Eduardo pode estar jogando). Já em Play = não tocar, esperar.
- Trava `tools/.trava_unity` (mkdir/dono.txt/rmdir) para Play e para mudanças de cena; segure o mínimo. Se estiver ocupada, prepare tudo e tente em 20–40 s.
- Play só com a trava, seguindo o protocolo (copiar save, sem_gravar, play_on, fundo_on, parar_play, devolver save + cmp, com_gravar). Nunca câmera temporária/RenderTexture em Play; prints ≤ 2560x1440 com cap_tela.cs.
- Um MonoBehaviour por arquivo. Cena com 0 blocos `--- !u!115`. Somente recursos grátis (som do item 9: gerar por código ou fonte CC0). Nada de build.
- Não piorar o que estava bom. Corrigir, nunca desligar. Procure antes de afirmar (diga onde procurou).
- Modelo 3D novo só vai ao Unity após aprovação do Eduardo (entregar prints do Blender e parar). Código/ajuste de valores pode ir direto.

## ENTREGA (curta, pt-BR)
Causa (arquivo:linha ou objeto), o que mudou, medição, print ANTES e DEPOIS (caminho completo), arquivos alterados, pendências.
