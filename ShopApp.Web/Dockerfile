# ===== BUILD =====
FROM node:20-alpine AS build

WORKDIR /app

# ✅ valore di default
ARG ANGULAR_CONFIGURATION=production
ENV ANGULAR_CONFIGURATION=${ANGULAR_CONFIGURATION}

COPY package*.json ./
RUN npm ci

COPY . .

RUN echo "Building Angular with configuration: $ANGULAR_CONFIGURATION" \
 && npm run build -- --configuration $ANGULAR_CONFIGURATION

# ===== RUNTIME =====
FROM nginx:alpine

# installa envsubst
RUN apk add --no-cache gettext

COPY --from=build /app/dist/ShopApp.Web/browser /usr/share/nginx/html

# template invece di config finale
COPY nginx.conf /etc/nginx/templates/default.conf.template

# entrypoint che fa la sostituzione
CMD envsubst '${API_BASE_URL}' \
    < /etc/nginx/templates/default.conf.template \
    > /etc/nginx/conf.d/default.conf \
    && nginx -g 'daemon off;'

EXPOSE 80