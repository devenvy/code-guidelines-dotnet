#!/usr/bin/env bash
# Writes test/Corpus/global.json so builds run from test/Corpus use an SDK of the given channel
# (e.g. 9.0), keeping the repository's MSBuild SDK and test runner settings.
#
#   eng/use-sdk.sh <channel> [preview]
set -euo pipefail

channel=${1:?usage: eng/use-sdk.sh <channel> [preview]}
preview=${2:-false}
root=$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)

# A prerelease SDK sorts below <channel>.100, so previews ask for the lowest prerelease instead.
version="$channel.100"
if [ "$preview" = "true" ]; then
  version="$channel.100-alpha.0"
fi

jq --arg version "$version" --argjson prerelease "$preview" \
  '.sdk = { version: $version, rollForward: "latestFeature", allowPrerelease: $prerelease }' \
  "$root/global.json" >"$root/test/Corpus/global.json"
cat "$root/test/Corpus/global.json"
