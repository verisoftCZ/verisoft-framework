FROM node:24-bookworm-slim AS build
WORKDIR /app
ENV NX_DAEMON=false
COPY package.json package-lock.json ./
RUN npm ci --no-audit --no-fund
COPY . .
RUN npx nx build Demo.Frontend --baseHref=/demo/

FROM nginx:stable-alpine
COPY Demo.Frontend/nginx.conf /etc/nginx/conf.d/default.conf
COPY --from=build /app/dist/demo/browser/ /usr/share/nginx/html/
EXPOSE 80
