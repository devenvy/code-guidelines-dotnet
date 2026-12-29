#!/usr/bin/env bash
# Prints the version the next release gets, from the newest vX.Y.Z tag:
#   - no tag yet                                   -> 1.0.0
#   - nothing shipped changed since the tag        -> exit 3 (no release)
#   - a rule was added, removed or its severity changed -> next minor
#   - anything else shipped changed                -> next patch
# Shipped content: src/CodeGuidelines, the master .editorconfig, and the versions of the analyzer
# packages the package forwards. Majors are cut by hand.
set -euo pipefail

# prerelease tags (v2.0.0-rc.1) are skipped, so the release after them is still 2.0.0
last=$(git describe --tags --abbrev=0 --match 'v[0-9]*' --exclude '*-*' 2>/dev/null || true)
if [ -z "$last" ]; then
  echo 1.0.0
  exit 0
fi

shipped=$(grep -oE 'PackageReference Include="[^"]+"' src/CodeGuidelines/CodeGuidelines.csproj | cut -d'"' -f2 | paste -sd'|' -)
analyzer_versions() { git show "$1:Directory.Packages.props" | grep -E "Include=\"($shipped)\"" || true; }
rules() { git show "$1:.editorconfig" | grep -oE '^dotnet_diagnostic\.[A-Za-z0-9_]+\.severity = [a-z]+' | sort || true; }

if git diff --quiet "$last" HEAD -- src/CodeGuidelines .editorconfig \
  && [ "$(analyzer_versions "$last")" = "$(analyzer_versions HEAD)" ]; then
  exit 3
fi

version=${last#v}
IFS=. read -r major minor patch <<<"${version%%-*}"
if [ "$(rules "$last")" != "$(rules HEAD)" ]; then
  echo "$major.$((minor + 1)).0"
else
  echo "$major.$minor.$((patch + 1))"
fi
