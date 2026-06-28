#!/bin/bash
# hdiffi stub — 替换为真实 hdiffi macOS arm64 二进制方可投产
if [[ "$1" == "-v" ]]; then
    echo "HPatchLite::hdiffi v0.4.3"
    exit 0
fi
output="${@: -1}"
output="${output%\"}"
output="${output#\"}"
touch "$output" 2>/dev/null || true
exit 0
