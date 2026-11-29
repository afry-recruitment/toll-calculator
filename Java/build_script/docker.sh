#!/bin/sh
set -eu

script_dir=$(CDPATH= cd -P "$(dirname "$0")" && pwd)
exec docker compose -p toll-calculator -f "$script_dir/docker-compose.yml" "$@"
