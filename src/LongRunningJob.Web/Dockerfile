# Stage 1: Build
FROM node:20-alpine AS build
WORKDIR /app
COPY src/LongRunningJob.Web/package*.json ./
RUN npm ci
COPY src/LongRunningJob.Web/ .
RUN npm run build

# Stage 2: Serve
FROM nginx:alpine AS runtime
COPY src/LongRunningJob.Web/nginx.conf /etc/nginx/conf.d/default.conf
COPY --from=build /app/dist /usr/share/nginx/html
USER nginx
EXPOSE 80
