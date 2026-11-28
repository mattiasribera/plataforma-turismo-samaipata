# ════════════════════════════════════════════════════════════
# samaipata-web — Dockerfile (Next.js 14 Dev Mode for Docker)
# ════════════════════════════════════════════════════════════
# Usa next dev en lugar de build standalone para evitar
# dependencias de API durante el build stage.
# Puerto: 3000

FROM node:20-alpine AS base
WORKDIR /app

RUN apk add --no-cache libc6-compat

# ── Dependencies ───────────────────────────────────────────
COPY package.json package-lock.json ./
RUN npm ci

# ── Source ─────────────────────────────────────────────────
COPY . .

ENV NODE_ENV=development
ENV NEXT_TELEMETRY_DISABLED=1

EXPOSE 3000

CMD ["npm", "run", "dev", "--", "-H", "0.0.0.0", "-p", "3000"]
