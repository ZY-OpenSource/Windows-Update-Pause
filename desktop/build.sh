#!/bin/sh
set -eu
root="${1:-/private/tmp/wup-build}"
"$root/sdk/dotnet" "$root/sdk/sdk/8.0.428/Roslyn/bincore/csc.dll" -noconfig -lib:"$root/build/.NETFramework/v4.8" @compile.rsp
