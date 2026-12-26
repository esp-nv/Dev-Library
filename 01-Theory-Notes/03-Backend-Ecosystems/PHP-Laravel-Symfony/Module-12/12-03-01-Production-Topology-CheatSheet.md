[⬅️ 12-03-00. Продукционна топология: зони на доверие, изолация на runtime, хранилища и жизнен цикъл](12-03-00-Production-Topology-And-Compose.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 12 — Capstone Production Reference Architecture](README.md) | [➡️ 12-04-00. Пълен CI/CD pipeline и Expand–Contract](12-04-00-CICD-Pipeline-And-Expand-Contract.md)

---

# 12-03-01. Продукционна топология CheatSheet (Синтаксис)

## 1. `compose.prod.yaml`

```yaml
services:
  proxy:
    image: nginx:1.27-alpine
    ports:
      - "443:443"
    volumes:
      - ./deploy/nginx/default.conf:/etc/nginx/conf.d/default.conf:ro
      - /etc/letsencrypt:/etc/letsencrypt:ro
    networks:
      - edge
      - internal
    depends_on:
      app:
        condition: service_healthy
    read_only: true
    tmpfs:
      - /var/cache/nginx:size=32m
      - /var/run:size=8m
      - /tmp:size=16m,mode=1777
    cap_drop:
      - ALL
    security_opt:
      - no-new-privileges:true
    deploy:
      resources:
        limits:
          cpus: "1.0"
          memory: 256M
    stop_grace_period: 20s
    restart: unless-stopped

  app:
    image: ghcr.io/org/orderflow:\${APP_TAG:?required}
    env_file:
      - /etc/orderflow/app.env
    networks:
      - internal
    depends_on:
      postgres:
        condition: service_healthy
      redis:
        condition: service_healthy
    healthcheck:
      test: ["CMD", "php", "/app/bin/console.php", "health:ready"]
      interval: 10s
      timeout: 3s
      retries: 3
      start_period: 15s
    read_only: true
    tmpfs:
      - /tmp:size=64m,mode=1777
    cap_drop:
      - ALL
    security_opt:
      - no-new-privileges:true
    deploy:
      resources:
        limits:
          cpus: "2.0"
          memory: 1G
    stop_grace_period: 30s
    restart: unless-stopped

  outbox-relay:
    image: ghcr.io/org/orderflow:\${APP_TAG:?required}
    command:
      - "php"
      - "/app/bin/outbox-relay.php"
      - "--batch=200"
      - "--sleep-ms=250"
      - "--max-runtime=300"
    env_file:
      - /etc/orderflow/relay.env
    networks:
      - internal
    depends_on:
      postgres:
        condition: service_healthy
    read_only: true
    tmpfs:
      - /tmp:size=32m,mode=1777
    cap_drop:
      - ALL
    security_opt:
      - no-new-privileges:true
    deploy:
      resources:
        limits:
          cpus: "1.0"
          memory: 512M
    stop_grace_period: 30s
    restart: unless-stopped

  postgres:
    image: postgres:16-alpine
    command:
      - "postgres"
      - "-c"
      - "max_connections=100"
      - "-c"
      - "shared_buffers=1GB"
      - "-c"
      - "statement_timeout=5000"
      - "-c"
      - "idle_in_transaction_session_timeout=10000"
    env_file:
      - /etc/orderflow/postgres.env
    volumes:
      - pg_data:/var/lib/postgresql/data
    networks:
      - internal
    healthcheck:
      test: ["CMD-SHELL", "pg_isready -U postgres"]
      interval: 10s
      timeout: 3s
      retries: 5
    deploy:
      resources:
        limits:
          cpus: "2.0"
          memory: 2G
    stop_grace_period: 60s
    restart: unless-stopped

  redis:
    image: redis:7.4-alpine
    command:
      - "redis-server"
      - "--appendonly"
      - "yes"
      - "--maxmemory"
      - "512mb"
      - "--maxmemory-policy"
      - "allkeys-lru"
    volumes:
      - redis_data:/data
    networks:
      - internal
    healthcheck:
      test: ["CMD", "redis-cli", "ping"]
      interval: 10s
      timeout: 2s
      retries: 5
    deploy:
      resources:
        limits:
          cpus: "0.5"
          memory: 640M
    stop_grace_period: 20s
    restart: unless-stopped

networks:
  edge:
  internal:
    internal: true

volumes:
  pg_data:
  redis_data:
```

## 2. `deploy/nginx/default.conf`

```nginx
server {
    listen 443 ssl;
    http2 on;
    server_name api.orderflow.example;

    ssl_certificate     /etc/letsencrypt/live/api.orderflow.example/fullchain.pem;
    ssl_certificate_key /etc/letsencrypt/live/api.orderflow.example/privkey.pem;
    ssl_protocols       TLSv1.2 TLSv1.3;

    client_max_body_size 1m;
    client_body_timeout  10s;
    keepalive_timeout    30s;
    server_tokens        off;

    location / {
        include fastcgi_params;
        fastcgi_pass app:9000;
        fastcgi_param SCRIPT_FILENAME /app/public/index.php;
        fastcgi_param HTTP_PROXY "";
        fastcgi_connect_timeout 3s;
        fastcgi_send_timeout    10s;
        fastcgi_read_timeout    15s;
    }
}
```

## 3. `deploy/php/zz-production.conf` (PHP-FPM pool)

```ini
[www]
user = www-data
group = www-data
listen = 9000

pm = static
pm.max_children = 16
pm.max_requests = 500
request_terminate_timeout = 10s
catch_workers_output = yes
decorate_workers_output = no
clear_env = no
```

## 4. Оперативни команди

```bash
# Валидация на финалния Compose манифест
APP_TAG=2026.12.26-1 docker compose -f compose.prod.yaml config --quiet

# Стартиране и проверка на health статусите
APP_TAG=2026.12.26-1 docker compose -f compose.prod.yaml up -d
docker compose -f compose.prod.yaml ps

# Обновяване само на приложението и worker-а без рестарт на PostgreSQL и Redis
APP_TAG=2026.12.26-2 docker compose -f compose.prod.yaml up -d --no-deps app outbox-relay

# Проверка на ресурсите и последните логове
docker stats --no-stream
docker compose -f compose.prod.yaml logs --tail=100 app outbox-relay
```

---

[⬅️ 12-03-00. Продукционна топология: зони на доверие, изолация на runtime, хранилища и жизнен цикъл](12-03-00-Production-Topology-And-Compose.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 12 — Capstone Production Reference Architecture](README.md) | [➡️ 12-04-00. Пълен CI/CD pipeline и Expand–Contract](12-04-00-CICD-Pipeline-And-Expand-Contract.md)

© 2026 Dev-Library / 12-03-01. Продукционна топология CheatSheet
