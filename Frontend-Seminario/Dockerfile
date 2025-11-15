# ---------- Build Angular ----------
FROM node:20-alpine AS build
WORKDIR /app
COPY package*.json ./
RUN npm ci
COPY . .
RUN npm run build

# ---------- Runtime Nginx ----------
FROM nginx:alpine
COPY nginx.conf /etc/nginx/conf.d/default.conf
COPY --from=build /app/dist/reddiff-frontend /usr/share/nginx/html/

RUN printf '%s\n' \
    '#!/bin/sh' \
    'set -eu' \
    'TARGET="/usr/share/nginx/html/assets/runtime-config.js"' \
    'mkdir -p "$(dirname "$TARGET")"' \
    ': "${GOOGLE_CLIENT_ID:=}"' \
    'echo "window.__appConfig={googleClientId:\"${GOOGLE_CLIENT_ID}\"};" > "$TARGET"' \
    'echo "[startup] wrote $TARGET (GOOGLE_CLIENT_ID=${GOOGLE_CLIENT_ID:-<empty>})"' \
    'exec nginx -g "daemon off;"' \
    > /docker-entrypoint.sh \
    && chmod +x /docker-entrypoint.sh

EXPOSE 80
ENV GOOGLE_CLIENT_ID=""
CMD ["/docker-entrypoint.sh"]
