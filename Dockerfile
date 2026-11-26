# syntax=docker/dockerfile:1

# Kavita Custom — 从源码构建（仓库内不再存任何发布压缩包）
#
# 本地源码构建：
#   docker build -t kavita-custom:1.0.0.0 .
#
# 直接拉取 GitHub 源码构建（无需先克隆到本地）：
#   docker build -t kavita-custom:1.0.0.0 https://github.com/RexLee0929/KavitaCustom.git#main
#
# 仅支持 linux/amd64（与官方发布目标一致）。

########################################
# 1) 前端：Node 24 构建 Angular 产物
########################################
FROM node:24-bookworm-slim AS web
WORKDIR /src/UI/Web

# 先只拷贝依赖清单，命中 Docker 层缓存
COPY UI/Web/package.json UI/Web/package-lock.json ./
RUN npm ci --legacy-peer-deps

COPY UI/Web/ ./
RUN npm run prod

########################################
# 2) 后端：.NET 10 SDK 发布自包含 linux-x64
########################################
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY global.json ./
COPY . ./
RUN dotnet publish Kavita.Server/Kavita.Server.csproj \
      -c Release \
      -r linux-x64 \
      --self-contained true \
      -p:PublishSingleFile=false \
      -o /out

########################################
# 3) 运行时：与官方镜像一致的基础依赖
########################################
FROM ubuntu:noble

ENV DEBIAN_FRONTEND=noninteractive

RUN apt-get update \
  && apt-get install -y --no-install-recommends \
       libicu-dev libgdiplus curl tzdata libjemalloc2 \
  && rm -rf /var/lib/apt/lists/*

WORKDIR /kavita

# 后端发布产物 + 前端 wwwroot
COPY --from=build /out/ ./
COPY --from=web /src/UI/Web/dist/browser/ ./wwwroot/

# 清理设计时目录；初始配置取自源码目录（publish 输出不含 config/appsettings.json）
COPY Kavita.Server/config/appsettings.json /tmp/config/appsettings.json
RUN rm -rf /kavita/BuildHost-net472 /kavita/BuildHost-netcore \
  && mkdir -p /kavita/config \
  && mv /kavita/Kavita.Server /kavita/Kavita \
  && chmod +x /kavita/Kavita

COPY entrypoint.sh /entrypoint.sh
RUN chmod +x /entrypoint.sh

EXPOSE 5000

HEALTHCHECK --interval=30s --timeout=15s --start-period=30s --retries=3 \
  CMD curl -fsS http://localhost:5000/api/health || exit 1

ENV DOTNET_RUNNING_IN_CONTAINER=true
ENV TZ=UTC

ENTRYPOINT ["/bin/bash"]
CMD ["/entrypoint.sh"]
