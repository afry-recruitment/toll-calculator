#!/bin/sh
set -eu

script_dir=$(CDPATH= cd -P "$(dirname "$0")" && pwd)
project_dir=$script_dir
build_script_dir="$project_dir/build_script"

fail() {
    printf 'ERROR: %s\n' "$*" >&2
    exit 1
}

check_docker() {
    command -v docker >/dev/null 2>&1 || fail "Docker is required."
    docker info >/dev/null 2>&1 || fail "Docker daemon is unavailable."
    docker compose version >/dev/null 2>&1 || fail "Docker Compose v2 is required."
}

start_services() {
    check_docker
    for service in "$@"; do
        case "$service" in
            backend)
                [ -f "$project_dir/backend/target/toll-calculator-backend.jar" ] ||
                    fail "Backend artifact is missing. Build the backend first."
                ;;
            frontend)
                [ -f "$project_dir/frontend/dist/index.html" ] ||
                    fail "Frontend build is missing. Build the frontend first."
                ;;
        esac
    done
    sh "$build_script_dir/docker.sh" up -d "$@"
}

logs_menu() {
    check_docker
    while :; do
        cat <<'EOF'

Se loggar (Docker)
  1) Alla
  2) Backend
  3) Frontend
  0) Tillbaka
EOF
        printf 'Välj: '
        IFS= read -r choice || return 0
        case "$choice" in
            1) sh "$build_script_dir/docker.sh" logs --tail 100 ;;
            2) sh "$build_script_dir/docker.sh" logs --tail 100 backend ;;
            3) sh "$build_script_dir/docker.sh" logs --tail 100 frontend ;;
            0) return 0 ;;
            *) printf 'Ogiltigt val.\n' >&2 ;;
        esac
    done
}

stop_menu() {
    check_docker
    while :; do
        cat <<'EOF'

Stoppa
  1) Stoppa allt
  2) Backend
  3) Frontend
  0) Tillbaka
EOF
        printf 'Välj: '
        IFS= read -r choice || return 0
        case "$choice" in
            1) sh "$build_script_dir/docker.sh" stop || printf 'Kunde inte stoppa tjänsterna.\n' >&2 ;;
            2) sh "$build_script_dir/docker.sh" stop backend || printf 'Kunde inte stoppa backend.\n' >&2 ;;
            3) sh "$build_script_dir/docker.sh" stop frontend || printf 'Kunde inte stoppa frontend.\n' >&2 ;;
            0) return 0 ;;
            *) printf 'Ogiltigt val.\n' >&2 ;;
        esac
    done
}

clean_docker() {
    cat <<'EOF'

VARNING: Rensningen påverkar hela Docker-miljön, även andra projekt.
Containrar, images, volymer (inklusive databaser), nätverk och byggcache kan tas bort.
EOF
    printf 'Skriv JA för att fortsätta: '
    IFS= read -r confirmation || return 0
    if [ "$confirmation" != "JA" ]; then
        printf 'Rensningen avbröts.\n'
        return 0
    fi
    check_docker
    bash "$build_script_dir/clean-docker.sh" || printf 'Docker-rensningen misslyckades.\n' >&2
}

start_menu() {
    while :; do
        cat <<'EOF'

Starta
  1) Starta allt
  2) Backend
  3) Frontend
  0) Tillbaka
EOF
        printf 'Välj: '
        IFS= read -r choice || return 0
        case "$choice" in
            1) start_services backend frontend ;;
            2) start_services backend ;;
            3) start_services frontend ;;
            0) return 0 ;;
            *) printf 'Ogiltigt val.\n' >&2 ;;
        esac
    done
}

build_menu() {
    sh "$build_script_dir/build_tollcalculator.sh"
}

full_restart() {
    check_docker
    if ! command -v mvn >/dev/null 2>&1; then
        printf 'Maven krävs; tjänsterna har inte stoppats.\n' >&2
        return
    fi
    printf '\nStoppar backend och frontend...\n'
    if ! sh "$build_script_dir/docker.sh" stop backend frontend; then
        printf 'Kunde inte stoppa tjänsterna; omstarten avbröts.\n' >&2
        return
    fi
    if ! sh "$build_script_dir/build_tollcalculator.sh" all; then
        printf 'Bygget misslyckades; tjänsterna startades inte.\n' >&2
        return
    fi
    printf '\nStartar backend och frontend...\n'
    if ! start_services backend frontend; then
        printf 'Kunde inte starta tjänsterna.\n' >&2
    fi
}

show_urls() {
    cat <<'EOF'

Konfigurerade lokala URL:er
Frontend   http://127.0.0.1:5173
Backend    http://127.0.0.1:8081
Admin API  http://127.0.0.1:8081/api/admin/settings
Period API http://127.0.0.1:8081/api/admin/toll-periods
Vehicle API http://127.0.0.1:8081/api/vehicles
Simulation API http://127.0.0.1:8081/api/traffic-simulation

URL:erna är konfigurerade adresser. Välj Starta och kontrollera Docker-loggar
om tjänsterna inte svarar.
EOF
}

main_menu() {
    while :; do
        cat <<'EOF'

Toll calculator
  1) Bygg
  2) Starta
  3) Se loggar
  4) Stoppa
  5) Rensa Docker
  6) Visa URL:er
  7) Full Restart (inklusive ombygge)
  0) Avsluta
EOF
        printf 'Välj: '
        IFS= read -r choice || return 0
        case "$choice" in
            1) build_menu ;;
            2) start_menu ;;
            3) logs_menu ;;
            4) stop_menu ;;
            5) clean_docker ;;
            6) show_urls ;;
            7) full_restart ;;
            0) return 0 ;;
            *) printf 'Ogiltigt val.\n' >&2 ;;
        esac
    done
}

if [ "$#" -gt 0 ]; then
    fail "This launcher is interactive; run it without arguments."
fi

main_menu
