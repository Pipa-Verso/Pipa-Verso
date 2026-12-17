#!/bin/bash
# t9_foto.sh nome "px;py;pz;ax;ay;az"
cd "D:/Pipa Verse/Pipa-Verse/tools"
sed "s#@ARG@#$2#g" ue/rs/t9_cam_tpl.cs > ue/rs/t9_cam.cs; bash rs.sh t9_cam.cs 40 | grep -o '"result":"[^"]*"'
sed "s#@ARG@#$1#g" ue/rs/cap_tela.cs > ue/rs/cap_t9.cs
# espera 2 quadros: roda um no-op
bash rs.sh so_play.cs 30 >/dev/null; bash rs.sh cap_t9.cs 30 | grep -o '"result":"[^"]*"'
