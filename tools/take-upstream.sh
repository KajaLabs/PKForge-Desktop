#!/usr/bin/env bash
# Brings a release of PKForge into the desktop version: tools/take-upstream.sh v3.3.3
# When both changed the same lines it stops with git's merge open: settle the files it names, then `git commit`.
set -euo pipefail
cd "$(dirname "$0")/.."
tag=$1
git fetch -q --no-tags "${UPSTREAM:-https://github.com/sofianeelhor/PKForge.git}" "+refs/tags/$tag:refs/upstream/$tag"
git merge -q --no-ff --no-commit "refs/upstream/$tag" || [ -f "$(git rev-parse --git-path MERGE_HEAD)" ]
if [ -f "$(git rev-parse --git-path MERGE_HEAD)" ]; then
  # What concerns the repository and not the app stays the desktop version's own.
  git rm -rqf .github/workflows && git checkout -q HEAD -- .github/workflows
  git diff --name-only --diff-filter=U -- .github | while read -r file; do
    git checkout -q HEAD -- "$file" 2>/dev/null || git rm -qf "$file"
  done
  if [ -n "$(git diff --name-only --diff-filter=U)" ]; then
    echo "These files need a hand:"
    git diff --name-only --diff-filter=U
    exit 1
  fi
  git commit -q -m "Take PKForge $tag"
fi
git submodule update -q --init
