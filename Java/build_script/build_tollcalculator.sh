#!/bin/sh
set -eu

script_dir=$(CDPATH= cd -P "$(dirname "$0")" && pwd)
project_dir=$(CDPATH= cd -P "$script_dir/.." && pwd)
cd "$project_dir"

fail() {
    printf 'ERROR: %s\n' "$*" >&2
    exit 1
}

check_build_prerequisites() {
    command -v mvn >/dev/null 2>&1 || fail "Maven is required."
    command -v docker >/dev/null 2>&1 || fail "Docker is required."
    docker info >/dev/null 2>&1 || fail "Docker daemon is unavailable."
    docker compose version >/dev/null 2>&1 || fail "Docker Compose v2 is required."
}

build_backend() {
    check_build_prerequisites
    printf '\nBuilding and testing backend...\n'
    mvn -pl backend -am verify || return $?
    sh "$script_dir/docker.sh" build backend
}

build_frontend() {
    check_build_prerequisites
    printf '\nBuilding frontend...\n'
    mvn -pl frontend -am verify || return $?
    sh "$script_dir/docker.sh" build frontend
}

build_all() {
    check_build_prerequisites
    printf '\nBuilding and testing all Maven modules...\n'
    mvn verify || return $?
    sh "$script_dir/docker.sh" build
}

menu() {
    while :; do
        cat <<'EOF'

Bygg toll calculator
  1) Bygg alla moduler
  2) Bygg backend
  3) Bygg frontend
  0) Tillbaka
EOF
        printf 'Välj: '
        IFS= read -r choice || return 0
        case "$choice" in
            1) build_all ;;
            2) build_backend ;;
            3) build_frontend ;;
            0) return 0 ;;
            *) printf 'Ogiltigt val.\n' >&2 ;;
        esac
    done
}

if [ "$#" -gt 0 ]; then
    case "$1" in
        all) build_all ;;
        backend) build_backend ;;
        frontend) build_frontend ;;
        *) fail "Usage: $0 [all|backend|frontend]" ;;
    esac
    exit $?
fi

menu
