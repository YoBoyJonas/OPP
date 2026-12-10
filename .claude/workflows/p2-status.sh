#!/usr/bin/env bash
# Prints the finished step ids of the P2 task as a JSON array, e.g. ["C1","F1","MC"].
# C1..R1 come from ticked boxes on every branch. MC/MF/MM mean that lane has work and is fully merged.
repo="C:/Users/rapol/Desktop/OPP/OPP"
task="docs/tasks/p2-composite-flyweight-mediator.md"
integration="task/p2-composite-flyweight-mediator"
base="p2-lanes-base"
ids=""
for branch in "$integration" lane/composite lane/flyweight lane/mediator; do
  if git -C "$repo" rev-parse -q --verify "$branch" >/dev/null; then
    ids="$ids $(git -C "$repo" show "$branch:$task" 2>/dev/null | grep -oE '^- \[x\] \*\*[A-Z][0-9]\*\*' | grep -oE '[A-Z][0-9]')"
  fi
done
for pair in composite:MC flyweight:MF mediator:MM; do
  branch="lane/${pair%%:*}"
  git -C "$repo" rev-parse -q --verify "$branch" >/dev/null || continue
  has_work=$(git -C "$repo" rev-list --count "$base..$branch")
  unmerged=$(git -C "$repo" rev-list --count "$integration..$branch")
  if [ "$has_work" -gt 0 ] && [ "$unmerged" -eq 0 ]; then
    ids="$ids ${pair##*:}"
  fi
done
printf '%s\n' $ids | awk 'NF' | sort -u | awk 'BEGIN{printf "["} {printf "%s\"%s\"", (NR>1?",":""), $0} END{print "]"}'
