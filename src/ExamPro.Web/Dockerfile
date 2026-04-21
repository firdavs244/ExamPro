# syntax=docker/dockerfile:1.6
FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src

COPY src/ExamPro.Web/ExamPro.Web.csproj src/ExamPro.Web/
RUN dotnet restore src/ExamPro.Web/ExamPro.Web.csproj

COPY src/ExamPro.Web/ src/ExamPro.Web/
RUN dotnet publish src/ExamPro.Web/ExamPro.Web.csproj -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS runtime
WORKDIR /app

# Install curl for healthcheck
RUN apt-get update && apt-get install -y --no-install-recommends curl \
    && rm -rf /var/lib/apt/lists/*

# Non-root user (base image may already define 'app')
RUN getent group app || groupadd -r app; \
    id -u app >/dev/null 2>&1 || useradd -r -g app -d /app -s /sbin/nologin app

COPY --from=build /app/publish .
RUN mkdir -p /app/wwwroot/screenshots /app/wwwroot/uploads /app/wwwroot/models /app/wwwroot/js

# ── Download face-api.js model weights at build time (~6 MB) ──
ARG FACE_API_BASE=https://raw.githubusercontent.com/justadudewhohacks/face-api.js/master
RUN set -eux; \
    for f in tiny_face_detector_model-weights_manifest.json \
    tiny_face_detector_model-shard1 \
    face_landmark_68_tiny_model-weights_manifest.json \
    face_landmark_68_tiny_model-shard1 \
    face_recognition_model-weights_manifest.json \
    face_recognition_model-shard1 \
    face_recognition_model-shard2; do \
    curl -fsSL "$FACE_API_BASE/weights/$f" -o "/app/wwwroot/models/$f"; \
    done; \
    if [ ! -f /app/wwwroot/js/face-api.min.js ]; then \
    curl -fsSL "$FACE_API_BASE/dist/face-api.min.js" -o /app/wwwroot/js/face-api.min.js; \
    fi

RUN chown -R app:app /app

USER app
EXPOSE 8080
ENV ASPNETCORE_URLS=http://+:8080

HEALTHCHECK --interval=30s --timeout=5s --start-period=40s --retries=5 \
    CMD curl -fsS http://localhost:8080/health || exit 1

ENTRYPOINT ["dotnet", "ExamPro.Web.dll"]
