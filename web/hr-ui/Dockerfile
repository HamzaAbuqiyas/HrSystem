# Angular UI. Build from the REPO ROOT:
#   docker build -f web/hr-ui/Dockerfile -t hr-ui .

# ---------- Stage 1: BUILD (Node) ----------
FROM node:24-alpine AS build
WORKDIR /app
COPY web/hr-ui/package.json web/hr-ui/package-lock.json ./
RUN npm ci
COPY web/hr-ui/ ./
RUN npx ng build --configuration production

# ---------- Stage 2: RUN (nginx serves the static files) ----------
FROM nginxinc/nginx-unprivileged:alpine AS final
# default.conf = HTTP (dev). docker-compose.prod.yml mounts nginx/prod.conf (HTTPS) over it, plus the certificate.
COPY web/hr-ui/nginx/security-headers.conf /etc/nginx/snippets/security-headers.conf
COPY web/hr-ui/nginx/default.conf /etc/nginx/conf.d/default.conf
COPY --from=build /app/dist/hr-ui/browser /usr/share/nginx/html
EXPOSE 8080
