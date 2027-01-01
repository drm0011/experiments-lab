FROM node:24-alpine@sha256:8a32c8cf649a49915a66e81e7a609223c708d0adabf288ee3f4077d765542f85 AS build
WORKDIR /app
COPY package.json package-lock.json ./
RUN npm ci
COPY . .
RUN npm run build

# Only static files and nginx end up in the final image: no Node, npm or dev server.
FROM cgr.dev/chainguard/nginx@sha256:dbb76ce13d35ebf3d59a1d7bb9f3afc1cb294d420916b5ca045e62f9d6fce38f AS runtime
COPY nginx.conf /etc/nginx/conf.d/nginx.default.conf
COPY --from=build /app/dist /usr/share/nginx/html
EXPOSE 5174
