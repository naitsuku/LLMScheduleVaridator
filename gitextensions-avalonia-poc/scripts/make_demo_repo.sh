#!/bin/bash
# Creates a test repository with a few hundred commits, feature branches, merges and tags,
# to exercise the revision graph (lanes, merges, scrolling).  Usage: make_demo_repo.sh <dir> [commits]
set -e
dir=$1; n=${2:-300}
rm -rf "$dir"; mkdir -p "$dir"; cd "$dir"
git init -q -b master .
git config user.name "Dev"; git config user.email "dev@example.com"
export GIT_COMMITTER_DATE GIT_AUTHOR_DATE
t=1700000000
commit() { t=$((t + 3600)); GIT_AUTHOR_DATE="@$t +0000"; GIT_COMMITTER_DATE="$GIT_AUTHOR_DATE"; echo "$1" >> "${2:-log.txt}"; git add -A; git commit -q -m "$1"; }
authors=("Alice:alice@example.com" "Bob:bob@example.com" "Carol:carol@example.com" "Dev:dev@example.com")
commit "Initial commit"
i=1
while [ $i -lt $n ]; do
  a=${authors[$((i % 4))]}; git config user.name "${a%%:*}"; git config user.email "${a##*:}"
  case $((i % 25)) in
    5)  git checkout -q -b "feature/f$i"; for k in 1 2 3; do commit "Feature f$i part $k" "f$i.txt"; i=$((i+1)); done
        git checkout -q master; commit "Master work $i"; i=$((i+1))
        GIT_AUTHOR_DATE="@$((t+60))"; GIT_COMMITTER_DATE="$GIT_AUTHOR_DATE"; git merge -q --no-ff -m "Merge branch 'feature/f$((i-4))'" "feature/f$((i-4))" ;;
    12) git checkout -q -b "topic/t$i"; commit "Topic t$i start" "t$i.txt"; i=$((i+1)); git checkout -q master
        commit "Master change $i"; i=$((i+1)); git checkout -q "topic/t$((i-2))"; commit "Topic t$((i-2)) more" "t$((i-2)).txt"; i=$((i+1)); git checkout -q master ;;
    20) commit "Release prep $i"; git tag "v1.$((i / 25))" ;;
    *)  commit "Commit $i: change something" ;;
  esac
  i=$((i+1))
done
git checkout -q -b feature/current; commit "Work in progress" wip.txt
echo "uncommitted" >> log.txt; echo new > new.txt
