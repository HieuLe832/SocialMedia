#!/usr/bin/env bash
set -euo pipefail

script="$(realpath "${BASH_SOURCE[0]}")"
root="$(dirname "$script")"
cd "$root"

case "${1:-}" in
    --frontend)
        cd "$root/frontend"
        npm ci --prefer-offline --no-audit --no-fund
        exec npm run dev -- --strictPort
        ;;
    --backend)
        if [[ ! -f .env ]]; then
            umask 077
            sed "s/^Auth__SigningKey=$/Auth__SigningKey=$(openssl rand -hex 32)/" .env.example > .env
        fi

        set -a
        source .env
        set +a
        export Auth__SigningKey="${Auth__SigningKey:-$(openssl rand -hex 32)}"
        export ASPNETCORE_ENVIRONMENT=Development

        project="backend/SocialMedia.Api/SocialMedia.Api.csproj"
        migrations="backend/SocialMedia.Infrastructure/SocialMedia.Infrastructure.csproj"

        docker compose up -d --wait db
        dotnet tool restore
        dotnet restore "$project"
        dotnet build "$project" --no-restore
        dotnet ef database update --no-build --project "$migrations" --startup-project "$project"
        exec dotnet run --no-build --project "$project" --launch-profile http
        ;;
    "") ;;
    *)
        printf 'Usage: %s\n' "$script" >&2
        exit 2
        ;;
esac

for command in tmux docker dotnet node npm openssl; do
    if ! command -v "$command" >/dev/null; then
        printf 'Required tool is missing: %s\n' "$command" >&2
        exit 1
    fi
done

session="socialmedia-dev"
if tmux has-session -t "=$session" 2>/dev/null; then
    # Re-run any stopped service and keep an already running service attached.
    tmux list-panes -t "$session:dev" -F '#{pane_id} #{pane_dead}' |
        while read -r pane dead; do
            if [[ "$dead" == 1 ]]; then
                tmux respawn-pane -t "$pane"
            fi
        done
else
    frontend_pane="$(tmux new-session -d -P -F '#{pane_id}' -s "$session" -n dev -x 160 -y 40 -c "$root" -e "PATH=$PATH")"
    tmux set-option -w -t "$frontend_pane" remain-on-exit on
    tmux set-option -w -t "$frontend_pane" pane-border-status top
    tmux set-option -w -t "$frontend_pane" pane-border-format '#{pane_title}'
    tmux respawn-pane -k -t "$frontend_pane" bash "$script" --frontend
    backend_pane="$(tmux split-window -h -P -F '#{pane_id}' -t "$frontend_pane" -c "$root" bash "$script" --backend)"
    tmux select-pane -t "$backend_pane" -T Backend
    tmux select-pane -t "$frontend_pane" -T Frontend
fi

if [[ -n "${DISPLAY:-}${WAYLAND_DISPLAY:-}" ]]; then
    if command -v gnome-terminal >/dev/null; then
        exec gnome-terminal --window --geometry=160x40 -- env -u TMUX tmux attach-session -t "=$session"
    elif command -v x-terminal-emulator >/dev/null; then
        exec x-terminal-emulator -e env -u TMUX tmux attach-session -t "=$session"
    fi
fi

if [[ -n "${TMUX:-}" ]]; then
    exec tmux switch-client -t "=$session"
elif [[ -t 0 && -t 1 ]]; then
    exec tmux attach-session -t "=$session"
fi

printf 'Development session is running. Attach with: tmux attach -t %s\n' "$session"
