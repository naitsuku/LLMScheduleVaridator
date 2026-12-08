#!/bin/bash
# Build a project and summarise errors. Usage: errs.sh <proj>
HERE=$(cd "$(dirname "$0")" && pwd)
: "${GE_WORK:?set GE_WORK to the work directory}"
cd $GE_WORK
$HERE/build.sh "$1" > last.log 2>&1
grep -E ' error ' last.log | sed -E 's/ \[[^]]*\]$//' | sort -u > last_errors.txt
echo "errors: $(wc -l < last_errors.txt)"
sed -E 's|.*/scratchpad/||; s|\([0-9,]+\).*||' last_errors.txt | sed -E 's|/[^/]+$||' | sort | uniq -c | sort -rn | head -8
grep -oE "error CS[0-9]+: [^']*'[^']+'( does not contain a definition for '[^']+')?" last_errors.txt | sed -E "s/error (CS[0-9]+): [^']*'([^']+)'( does not contain a definition for '([^']+)')?/\1 \2 \4/" | sort | uniq -c | sort -rn | head -${2:-60}
