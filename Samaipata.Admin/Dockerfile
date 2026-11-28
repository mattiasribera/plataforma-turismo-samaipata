# ════════════════════════════════════════════════════════════
# Samaipata.Admin — Dockerfile (Vite + Nginx)
# ════════════════════════════════════════════════════════════
# Build con Node, servido con Nginx
# Puerto: 80

# ── STAGE 1: Build ─────────────────────────────────────────
FROM node:20-alpine AS builder
WORKDIR /app

ARG VITE_API_URL
ENV VITE_API_URL=${VITE_API_URL}

COPY package.json package-lock.json ./
RUN npm ci

COPY . .
RUN npm run build

# ── STAGE 2: Nginx ─────────────────────────────────────────
FROM nginx:alpine AS runner

# Copiar build estático
COPY --from=builder /app/dist /usr/share/nginx/html

# Configurar Nginx para SPA (redirigir todo a index.html)
RUN rm /etc/nginx/conf.d/default.conf
COPY nginx.conf /etc/nginx/conf.d/default.conf

EXPOSE 80

CMD ["nginx", "-g", "daemon off;"]
