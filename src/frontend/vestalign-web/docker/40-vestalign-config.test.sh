#!/usr/bin/env bash
# Tests for 40-vestalign-config.sh (CI hygiene job): valid environment -> JSON and nginx config; a missing or invalid
# value -> non-zero exit with a fixed message. Placeholder ids only.
set -euo pipefail

script="$(cd "$(dirname "$0")" && pwd)/40-vestalign-config.sh"
work=$(mktemp -d)
trap 'rm -rf "$work"' EXIT
failures=0

run() {
    env -i PATH="$PATH" VESTALIGN_CONFIG_DIR="$work/config" VESTALIGN_NGINX_CONF_DIR="$work" \
        AUTH_MODE=entra \
        ENTRA_CLIENT_ID=00000000-0000-4000-8000-0000000000b1 \
        ENTRA_AUTHORITY=https://example.ciamlogin.com/00000000-0000-4000-8000-0000000000e1 \
        ENTRA_API_SCOPE=api://00000000-0000-4000-8000-0000000000a1/access_as_user \
        ENTRA_REDIRECT_URI=https://vestalign.example \
        "$@" sh "$script"
}

expect() {
    if [ "$2" = "$3" ]; then echo "PASS $1"; else echo "FAIL $1: expected [$3], got [$2]"; failures=$((failures + 1)); fi
}

run TRUSTED_PROXY_CIDR=172.30.0.0/24,10.0.0.0/8 2>"$work/err"
expect 'valid env writes runtime-config.json' "$(cat "$work/config/runtime-config.json")" \
    '{"apiBaseUrl":"","auth":{"mode":"entra","clientId":"00000000-0000-4000-8000-0000000000b1","authority":"https://example.ciamlogin.com/00000000-0000-4000-8000-0000000000e1","apiScope":"api://00000000-0000-4000-8000-0000000000a1/access_as_user","redirectUri":"https://vestalign.example"}}'
expect 'trusted CIDRs become set_real_ip_from' "$(grep -c '^set_real_ip_from' "$work/00-trusted-proxy.conf")" '2'

run TRUSTED_PROXY_CIDR= 2>"$work/err"
expect 'empty TRUSTED_PROXY_CIDR trusts nobody' "$(grep -c '^set_real_ip_from' "$work/00-trusted-proxy.conf" || true)" '0'

for case in 'ENTRA_CLIENT_ID=|ENTRA_CLIENT_ID is required.' \
            'ENTRA_AUTHORITY=|ENTRA_AUTHORITY is required.' \
            'ENTRA_API_SCOPE=|ENTRA_API_SCOPE is required.' \
            'ENTRA_REDIRECT_URI=|ENTRA_REDIRECT_URI is required.' \
            'ENTRA_CLIENT_ID=not-a-guid"|ENTRA_CLIENT_ID has an invalid format.' \
            'AUTH_MODE=dev|AUTH_MODE must be entra.' \
            'TRUSTED_PROXY_CIDR=any|TRUSTED_PROXY_CIDR must be a comma-separated list of CIDR ranges.'; do
    setting=${case%%|*}
    message=${case#*|}
    status=0
    run "$setting" 2>"$work/err" || status=$?
    expect "$setting fails" "$status:$(cat "$work/err")" "1:vestalign-web: $message"
done

if [ "$failures" -ne 0 ]; then echo "$failures failure(s)."; exit 1; fi
echo 'All config script tests passed.'
