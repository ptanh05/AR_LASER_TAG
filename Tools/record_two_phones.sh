#!/bin/bash
# Ghi cùng lúc hai điện thoại đang cắm USB: ảnh màn hình, log, FPS, pin, nhiệt độ.
# Dùng: bash Tools/record_two_phones.sh [số phút] [serial1 serial2]
# Mỗi khi một trận kết thúc thì chụp bảng kết quả của cả hai máy. Dừng sớm: Ctrl+C.
# Ảnh chụp có thể thấy phòng và người thật, nên dữ liệu nằm ngoài thư mục dự án.

export MSYS_NO_PATHCONV=1
ADB="${ADB:-$LOCALAPPDATA/Android/Sdk/platform-tools/adb.exe}"
MINUTES="${1:-30}"
PKG=com.arlasertag.prototype
SAVE=/sdcard/Android/data/$PKG/files/player.json
OUT="${OUT:-$TEMP/arlt_duo_$(date +%m%d_%H%M%S)}"

S=("$2" "$3")
if [ -z "$2" ] || [ -z "$3" ]; then
    mapfile -t S < <(timeout 10 "$ADB" devices 2>/dev/null | tr -d '\r' | awk '$2=="device"{print $1}')
fi
if [ "${#S[@]}" -ne 2 ]; then
    echo "[duo] Cần đúng hai điện thoại, đang thấy ${#S[@]}: ${S[*]}"
    exit 1
fi
mkdir -p "$OUT/phone1" "$OUT/phone2" || exit 1

# Chỉ lọc \r ở lệnh trả về chữ. Lọc cả ảnh thì file PNG hỏng.
text(){ timeout 12 "$ADB" -s "$1" shell "$2" 2>/dev/null | tr -d '\r'; }
shot(){ timeout 12 "$ADB" -s "${S[$1]}" exec-out screencap -p > "$OUT/phone$(($1 + 1))/$2.png" 2>/dev/null; }
both_shots(){ shot 0 "$1" & local a=$!; shot 1 "$1" & local b=$!; wait $a $b; }
matches(){ text "$1" "cat $SAVE" | grep -o '"matches": *[0-9]*' | head -1 | tr -dc 0-9; }

LOGS=()
cleanup(){ kill "${LOGS[@]}" 2>/dev/null; wait "${LOGS[@]}" 2>/dev/null; echo "[duo] Xong, $n lượt ảnh, $ended trận: $OUT"; }

measure(){
    local s="${S[$1]}" d="$OUT/phone$(($1 + 1))" layer
    layer=$(text "$s" "dumpsys SurfaceFlinger --list" | grep "^SurfaceView.*$PKG" | head -1)
    if [ -n "$layer" ]; then
        text "$s" "dumpsys SurfaceFlinger --latency-clear '$layer'" >/dev/null
        sleep 2
        echo "$(date +%H:%M:%S) $(text "$s" "dumpsys SurfaceFlinger --latency '$layer'" | awk '
            NR>1&&$2>0&&$2<9e18{if(p){d=($2-p)/1e6;s+=d;c++;if(d>m)m=d;if(d>40)b++}p=$2}
            END{if(c)printf "fps %.1f max_ms %.0f slow %d",1000*c/s,m,b;else printf "fps n/a"}')" >> "$d/fps.txt"
    fi
    echo "$(date +%H:%M:%S) $(text "$s" "dumpsys battery" | awk -F: '/^ *(level|temperature)/{gsub(/ /,"");printf "%s=%s ",$1,$2}')" >> "$d/battery.txt"
}

n=0; ended=0
trap cleanup EXIT
trap 'exit 130' INT TERM
for i in 0 1; do
    "$ADB" -s "${S[$i]}" logcat -T 1 -v time -s Unity:V AndroidRuntime:E DEBUG:F > "$OUT/phone$((i + 1))/log.txt" 2>/dev/null &
    LOGS+=($!)
done
last="$(matches "${S[0]}")/$(matches "${S[1]}")"
echo "[duo] Máy 1 ${S[0]}, máy 2 ${S[1]}, ghi tối đa $MINUTES phút vào $OUT"

STOP=$((SECONDS + MINUTES * 60))
while [ $SECONDS -lt $STOP ]; do
    n=$((n + 1)); both_shots "$(printf %04d $n)"
    echo "$n $(date +%H:%M:%S)" >> "$OUT/times.txt"
    if [ $((n % 3)) -eq 0 ]; then
        measure 0 & a=$!; measure 1 & b=$!; wait $a $b
        now="$(matches "${S[0]}")/$(matches "${S[1]}")"
        if [ "$now" != "$last" ]; then
            ended=$((ended + 1)); last="$now"; both_shots "ket_qua_$ended"
            for i in 0 1; do text "${S[$i]}" "cat $SAVE" > "$OUT/phone$((i + 1))/player_$ended.json"; done
            echo "[duo] Trận $ended kết thúc ($now)"
        fi
    fi
    sleep "${PAUSE:-3}"
done
