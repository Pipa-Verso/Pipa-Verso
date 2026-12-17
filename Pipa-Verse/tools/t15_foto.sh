#!/bin/bash
# t15_foto.sh "x;y;z;pitch;yaw" nome  -> câmera na pose e print
cd "/d/Pipa Verse/Pipa-Verse/tools"
sed "s#@ARG@#$1#g" ue/rs/t15_cam.cs > ue/rs/t15_cam_tmp.cs; bash rs.sh t15_cam_tmp.cs 40 | grep -o '"result":"[^"]*"'
sleep 2
sed "s#@ARG@#$2#g" ue/rs/cap_tela.cs > ue/rs/cap_t15.cs; bash rs.sh cap_t15.cs 40 | grep -o '"result":"[^"]*"'
