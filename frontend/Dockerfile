# TaskFlow frontend — multi-stage build.
# Build the Angular app with Node, then serve the static bundle with nginx,
# which also reverse-proxies /api to the api service (same-origin, no CORS).

# ---- build stage -------------------------------------------------------------
FROM node:22-alpine AS build
WORKDIR /app

# Install dependencies first so the layer caches until the lockfile changes.
COPY package.json package-lock.json ./
RUN npm ci

# Build the production bundle (angular.json defaultConfiguration is production).
COPY . .
RUN npm run build

# ---- runtime stage -----------------------------------------------------------
FROM nginx:alpine AS runtime

# SPA fallback + /api reverse proxy.
COPY nginx.conf /etc/nginx/conf.d/default.conf

# @angular/build:application emits to dist/<project>/browser; project is "taskflow".
COPY --from=build /app/dist/taskflow/browser /usr/share/nginx/html

EXPOSE 80
