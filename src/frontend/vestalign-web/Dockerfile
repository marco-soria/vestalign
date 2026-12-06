# The web entry container (ADR-0008): the SPA, /api forwarding to the Api, security headers and the runtime config
# written at start. Build context: this folder. Base images pinned by multi-arch index digest; Dependabot proposes
# updates (docs/dev-environment.md).

# node:24-alpine (Node 24 LTS, as .node-version).
FROM node:25-alpine@sha256:bdf2cca6fe3dabd014ea60163eca3f0f7015fbd5c7ee1b0e9ccb4ced6eb02ef4 AS build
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
# runtime-config.json is written at start into /tmp; the committed dev file must not be served.
USER root
RUN rm -f /usr/share/nginx/html/runtime-config.json /usr/share/nginx/html/runtime-config.local.json
USER 101
COPY docker/default.conf /etc/nginx/conf.d/default.conf
COPY docker/security-headers.conf /etc/nginx/vestalign/security-headers.conf
COPY docker/proxy.conf /etc/nginx/vestalign/proxy.conf
COPY --chmod=755 docker/40-vestalign-config.sh /docker-entrypoint.d/40-vestalign-config.sh
EXPOSE 8080
