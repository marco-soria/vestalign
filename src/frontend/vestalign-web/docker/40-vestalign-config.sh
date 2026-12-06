#!/bin/sh
# Runs before nginx starts (the image's /docker-entrypoint.d hook; the entrypoint stops on a non-zero exit). Writes the
# SPA's runtime config and the trusted-proxy settings from environment variables (ADR-0008). Any missing or invalid
# value stops the container with a fixed message. The two output folders can be moved for the script test.
set -eu

config_dir=${VESTALIGN_CONFIG_DIR:-/tmp/vestalign}
nginx_conf_dir=${VESTALIGN_NGINX_CONF_DIR:-/etc/nginx/conf.d}

fail() {
    echo "vestalign-web: $1" >&2
    exit 1
}

# Identifiers only: the values go into JSON and nginx config, so quotes, spaces and backslashes are refused.
check() {
    name=$1
    value=$2
    pattern=$3
    [ -n "$value" ] || fail "$name is required."
    printf '%s' "$value" | grep -Eq "$pattern" || fail "$name has an invalid format."
}

# Compose runs Entra only: the development token issuer exists only in a Development Api (ADR-0006).
[ "${AUTH_MODE:-entra}" = entra ] || fail "AUTH_MODE must be entra."
ENTRA_CLIENT_ID=${ENTRA_CLIENT_ID:-}
ENTRA_AUTHORITY=${ENTRA_AUTHORITY:-}
ENTRA_API_SCOPE=${ENTRA_API_SCOPE:-}
ENTRA_REDIRECT_URI=${ENTRA_REDIRECT_URI:-}
check ENTRA_CLIENT_ID "$ENTRA_CLIENT_ID" '^[0-9a-fA-F-]{36}$'
check ENTRA_AUTHORITY "$ENTRA_AUTHORITY" '^https://[A-Za-z0-9.-]+/[A-Za-z0-9.-]+/?$'
check ENTRA_API_SCOPE "$ENTRA_API_SCOPE" '^api://[A-Za-z0-9.-]+/[A-Za-z0-9._-]+$'
check ENTRA_REDIRECT_URI "$ENTRA_REDIRECT_URI" '^https?://[A-Za-z0-9.-]+(:[0-9]{1,5})?(/[A-Za-z0-9._~/-]*)?$'

# apiBaseUrl empty: the Api is on this origin under /api (no CORS).
mkdir -p "$config_dir"
printf '{"apiBaseUrl":"","auth":{"mode":"entra","clientId":"%s","authority":"%s","apiScope":"%s","redirectUri":"%s"}}\n' \
    "$ENTRA_CLIENT_ID" "$ENTRA_AUTHORITY" "$ENTRA_API_SCOPE" "$ENTRA_REDIRECT_URI" > "$config_dir/runtime-config.json"

# The shared proxy in front of this container (contract row 7). Empty trusts nobody: X-Forwarded-* from callers is
# ignored and the client address is the TCP peer.
cidrs=$(printf '%s' "${TRUSTED_PROXY_CIDR:-}" | tr ',' ' ')
for cidr in $cidrs; do
    printf '%s' "$cidr" | grep -Eq '^[0-9A-Fa-f:.]+/[0-9]{1,3}$' ||
        fail "TRUSTED_PROXY_CIDR must be a comma-separated list of CIDR ranges."
done
{
    echo "# Written by 40-vestalign-config.sh at container start."
    echo 'geo $realip_remote_addr $vestalign_trusted_peer {'
    echo '    default 0;'
    for cidr in $cidrs; do echo "    $cidr 1;"; done
    echo '}'
    for cidr in $cidrs; do echo "set_real_ip_from $cidr;"; done
    echo 'real_ip_header X-Forwarded-For;'
    echo 'real_ip_recursive on;'
    # The caller's scheme only from a trusted proxy, and only http or https; otherwise this connection's scheme.
    echo 'map "$vestalign_trusted_peer:$http_x_forwarded_proto" $vestalign_forwarded_proto {'
    echo '    "~^1:(?<proto>https?)$" $proto;'
    echo '    default $scheme;'
    echo '}'
} > "$nginx_conf_dir/00-trusted-proxy.conf"
