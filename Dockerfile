ARG NODE_VERSION=20
ARG IMAGE_REGISTRY=docker.io
FROM ${IMAGE_REGISTRY}/node:${NODE_VERSION} AS builder

WORKDIR /app

COPY package*.json ./
RUN npm ci

COPY . .

ARG VITE_API_BASE_URL=https://localhost
ENV NODE_ENV=production
ENV CI=true
ENV VITE_API_BASE_URL=${VITE_API_BASE_URL}

RUN npm run build

FROM ${IMAGE_REGISTRY}/nginx:alpine AS runner

RUN rm /etc/nginx/conf.d/default.conf

COPY --from=builder /app/dist /usr/share/nginx/html

COPY nginx.conf /etc/nginx/conf.d/

HEALTHCHECK --interval=30s --timeout=3s \
  CMD wget -q --spider http://localhost:80/health || exit 1

EXPOSE 80

CMD ["nginx", "-g", "daemon off;"]
