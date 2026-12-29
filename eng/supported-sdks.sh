#!/usr/bin/env bash
# Prints the CI build matrix: every .NET channel Microsoft currently supports, plus previews, from the
# official release index. The matrix follows .NET releases and end-of-life dates without any change
# here.
#
# Each row builds the corpus for target framework net<channel> with an SDK of that channel. Channels
# older than MINIMUM_SDK are built with MINIMUM_SDK instead: the target framework is still supported,
# but an analyzer the package ships needs a newer compiler than that channel's SDK has.
#
# Writes matrix=<json> to $GITHUB_OUTPUT when set, otherwise prints the JSON.
set -euo pipefail

MINIMUM_SDK=9.0
INDEX_URL=https://dotnetcli.blob.core.windows.net/dotnet/release-metadata/releases-index.json

matrix=$(curl -fsSL --retry 3 "$INDEX_URL" | jq -c --arg min "$MINIMUM_SDK" '
  [ .["releases-index"][]
    | select(."support-phase" == "active" or ."support-phase" == "maintenance"
             or ."support-phase" == "preview" or ."support-phase" == "go-live")
    | { channel: ."channel-version",
        preview: (."support-phase" == "preview" or ."support-phase" == "go-live") }
    | .sdk = (if (.channel | tonumber) < ($min | tonumber) then $min else .channel end)
    | .tfm = "net" + .channel ]
  | (map(select(.preview | not) | .channel | tonumber) | max) as $newest
  | map(.primary = ((.preview | not) and (.channel | tonumber) == $newest))')

if [ "$(jq 'length' <<<"$matrix")" -eq 0 ]; then
  echo "::error::no supported .NET channels found in $INDEX_URL" >&2
  exit 1
fi

if [ -n "${GITHUB_OUTPUT:-}" ]; then
  echo "matrix=$matrix" >>"$GITHUB_OUTPUT"
fi
jq . <<<"$matrix"
