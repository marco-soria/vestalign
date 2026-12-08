# The web entry container (ADR-0008): the SPA, /api forwarding to the Api, security headers and the runtime config
# written at start. Build context: this folder. Base images pinned by multi-arch index digest; Dependabot proposes
# updates (docs/dev-environment.md).

# node:24-alpine (Node 24 LTS, as .node-version).
FROM node:24-alpine@sha256:c20202e30389495313c0525dea9595a486ff2b09dda6bdf40bf95706e2498a54 AS build
WORKDIR /src
# pnpm at the version in package.json's packageManager field.
RUN corepack enable
COPY package.json pnpm-lock.yaml pnpm-workspace.yaml ./
RUN pnpm install --frozen-lockfile
COPY . .
RUN pnpm run build

# nginxinc/nginx-unprivileged:stable-alpine (nginx 1.30.6); runs as uid 101.
FROM nginxinc/nginx-unprivileged:stable-alpine@sha256:f5116ed4606f3eb015dd4a8e28cb9b351476dc0ad4bc6e9f93b19cec130cdf03
COPY --from=build /src/dist/vestalign-web/browser /usr/share/nginx/html
# Release verification (contract row 15): the full commit SHA from CI (--build-arg VESTALIGN_SHA=<40 hex>); "dev" for
# local builds. Served as /version.json (replacing public/version.json, "dev" for ng serve) and set as the revision
# label; any other value fails the build.
ARG VESTALIGN_SHA=dev
LABEL org.opencontainers.image.revision=$VESTALIGN_SHA
# runtime-config.json is written at start into /tmp; the committed dev file must not be served.
USER root
RUN rm -f /usr/share/nginx/html/runtime-config.json /usr/share/nginx/html/runtime-config.local.json \
 && { printf '%s' "$VESTALIGN_SHA" | grep -Eqx '[0-9a-f]{40}|dev' \
      || { echo 'VESTALIGN_SHA must be a full lowercase 40-character commit SHA or dev.' >&2; exit 1; }; } \
 && printf '{"sha":"%s"}\n' "$VESTALIGN_SHA" > /usr/share/nginx/html/version.json
USER 101
COPY docker/default.conf /etc/nginx/conf.d/default.conf
COPY docker/security-headers.conf /etc/nginx/vestalign/security-headers.conf
COPY docker/proxy.conf /etc/nginx/vestalign/proxy.conf
COPY --chmod=755 docker/40-vestalign-config.sh /docker-entrypoint.d/40-vestalign-config.sh
EXPOSE 8080
