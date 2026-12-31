#!/usr/bin/env bash
# Brings a release of PKForge into the desktop version: tools/take-upstream.sh v3.3.3
# When both changed the same lines it stops with git's merge open: settle the files it names, then `git commit`.
set -euo pipefail
cd "$(dirname "$0")/.."
tag=$1
git fetch -q --no-tags "${UPSTREAM:-https://github.com/sofianeelhor/PKForge.git}" "+refs/tags/$tag:refs/upstream/$tag"
if ! git merge -q --no-edit -m "Take PKForge $tag" "refs/upstream/$tag"; then
  echo "These files need a hand:"
  git diff --name-only --diff-filter=U
  exit 1
fi
git submodule update -q --init
