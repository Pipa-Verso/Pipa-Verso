#!/bin/bash
# pg.sh "<ARG>" -> roda p31_play.cs no Play
cd "D:/Pipa Verse/Pipa-Verse/tools"
sed "s#@ARG@#$1#" ue/rs/p31_play.cs > ue/rs/p31_play_tmp.cs
timeout 100 bash rs.sh p31_play_tmp.cs 80 2>&1 | grep -o '"result":"[^"]*"\|error[^"]*' | head -3
