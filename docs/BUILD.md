# 构建指南

适用版本：Kavita Custom v1.0.0.0（上游 Kavita v0.9.1.4）
读者：需要自行编译发布包、构建镜像或分发镜像的维护者

本文说明两条构建路径：**源码构建发布包**（不依赖 Docker）与**构建 Docker 镜像**（多阶段，仓库内不需要预置产物），并覆盖镜像发布到仓库的流程。运行与升级见 [快速开始](QUICKSTART.md) 与 [运维手册](OPERATIONS.md)。

## 目录

1. [环境要求](#1-环境要求)
2. [源码构建发布包](#2-源码构建发布包)
3. [构建 Docker 镜像](#3-构建-docker-镜像)
4. [镜像结构与运行时](#4-镜像结构与运行时)
5. [发布镜像到 Docker Hub](#5-发布镜像到-docker-hub)
6. [产物与目录](#6-产物与目录)

## 1. 环境要求

| 组件 | 版本 | 用途 |
| --- | --- | --- |
| .NET SDK | 10.x | 后端编译；`global.json` 指定 `10.0.0`，`rollForward: latestMajor` |
| Node.js | 24.x | 前端使用 Angular 22，需要 Node 24 |
| npm | 随 Node 提供 | 安装前端依赖 |
| Bash | 任意现代版本 | 执行 `build-custom.sh` |
| Docker | 20.10 及以上，含 Compose v2 插件 | 构建与运行镜像 |

只构建镜像时，本机无需安装 .NET 与 Node：Dockerfile 在容器内完成两步编译。只有执行 `build-custom.sh` 才需要本机工具链。

仓库是**纯源码树**，不存放发布压缩包、`node_modules`、`wwwroot`、`_output` 等构建产物；构建输出一律写到仓库外。

## 2. 源码构建发布包

### 2.1 执行

在仓库根目录运行，参数为 .NET RID，省略时默认 `linux-x64`：

```bash
bash build-custom.sh            # 等价于 bash build-custom.sh linux-x64
```

参数为 .NET RID，默认 `linux-x64`，与容器部署目标一致；其他 RID 未逐一验证。

### 2.2 脚本流程

1. 若 `UI/Web/node_modules` 不存在，执行 `npm ci --legacy-peer-deps`；已存在则直接复用，不做清理。
2. 在 `UI/Web/` 执行 `npm run prod`，生成压缩后的前端产物。
3. 把 `UI/Web/dist/browser/*` 覆盖复制到 `Kavita.Server/wwwroot/`。
4. 执行 `dotnet publish Kavita.Server -c Release -r <RID> --self-contained`，输出到仓库外的 `../_output/<RID>/Kavita/`。
5. 删除 `BuildHost-net472`、`BuildHost-netcore` 与 `config/cache-long`；复制 `INSTALL.txt` 为 `README.txt`、`LICENSE` 为 `LICENSE.txt`；把 apphost 改名为 `Kavita`；生成 `config/appsettings-init.json`。
6. 打包为 `../_output/kavita-<RID>.tar.gz`，顶层目录为 `Kavita/`。

脚本启用 `set -e`，任一步失败即退出。产物路径会打印在最后一行 `DONE: ...`。

### 2.3 与上游脚本的差异

上游 `build.sh` 仍保留在仓库中，行为差异有两点：它会无条件执行 `npm ci`（删除并重装依赖），且 `_output` 输出在仓库内部。日常构建请用 `build-custom.sh`。

发布包内容包含可执行文件、程序集、`wwwroot/`、`I18N/`、`EmailTemplates/` 与 `config/appsettings-init.json`。

## 3. 构建 Docker 镜像

### 3.1 执行

在仓库根目录执行，`. `表示以当前目录为构建上下文：

```bash
docker build -t kavita-custom:1.0.0.0 .
```

也可以不克隆源码，由 Docker 拉取仓库作为上下文：

```bash
docker build -t kavita-custom:1.0.0.0 https://github.com/RexLee0929/KavitaCustom.git#main
```

成功后输出 `naming to docker.io/library/kavita-custom:1.0.0.0`。确认：

```bash
docker images kavita-custom
```

### 3.2 多阶段结构

| 阶段 | 基础镜像 | 关键动作 |
| --- | --- | --- |
| `web` | `node:24-bookworm-slim` | 先拷贝 `package.json` / `package-lock.json` 并 `npm ci --legacy-peer-deps`，再拷贝源码执行 `npm run prod` |
| `build` | `mcr.microsoft.com/dotnet/sdk:10.0` | `dotnet publish -r linux-x64 --self-contained -p:PublishSingleFile=false` |
| 运行时 | `ubuntu:noble` | 安装 `libicu-dev`、`libgdiplus`、`curl`、`tzdata`、`libjemalloc2`，拷贝后端产物与前端 `wwwroot` |

运行时阶段还会删除 `BuildHost-*`、把 apphost `Kavita.Server` 改名为 `Kavita`，并从源码目录复制 `Kavita.Server/config/appsettings.json` 到镜像内 `/tmp/config/appsettings.json`（`publish` 输出不含该文件）。

### 3.3 构建上下文与缓存

`.dockerignore` 排除了 `.git`、`.gitignore`、`_output`、`**/bin`、`**/obj`、`**/node_modules`、`UI/Web/dist`、`Kavita.Server/wwwroot`、编辑器目录、`*.user`、`*.db*` 与 `/config`。因此构建上下文只含源码，本地的配置目录与数据库不会进入镜像。

缓存行为：

- 依赖层在 `package.json` / `package-lock.json` 未变时命中缓存，重建只重跑 `COPY UI/Web/` 之后的层。
- 源码改动只影响 `COPY . ./` 之后的层。
- 依赖清单、基础镜像或构建参数有变但缓存未失效时，强制重建：

```bash
docker build --no-cache -t kavita-custom:1.0.0.0 .
```

### 3.4 平台限制

镜像固定构建 `linux/amd64`。在 `arm64` 主机上构建需要 QEMU 模拟，耗时会显著增加；如需原生 ARM 镜像，需要修改 `-r linux-x64` 为 `linux-arm64` 并调整基础镜像，目前未验证。

## 4. 镜像结构与运行时

| 项目 | 值 |
| --- | --- |
| 工作目录 | `/kavita` |
| 入口 | `/entrypoint.sh`，最终 `exec ./Kavita` |
| 监听端口 | `5000` |
| 健康检查 | `curl -fsS http://localhost:5000/api/health`，间隔 30s、超时 15s、启动宽限 30s、重试 3 次 |
| 默认时区 | `TZ=UTC` |
| 配置初始化 | `/kavita/config/appsettings.json` 不存在时，从 `/tmp/config/appsettings.json` 复制 |
| 内存分配器 | 存在 `libjemalloc.so.2` 时通过 `LD_PRELOAD` 启用；找不到仅打印提示，不阻断启动 |
| 运行用户 | root；入口脚本中的 PUID/PGID 逻辑已被上游注释 |

路径、环境变量与挂载建议见 [配置参考 · 容器运行参数](CONFIGURATION.md#5-容器运行参数)。

## 5. 发布镜像到 Docker Hub

### 5.1 准备

1. 在 Docker Hub 创建仓库，例如 `<用户名>/kavita-custom`。
2. 确认账号有推送权限，`docker login` 成功。
3. 镜像 tag 与仓库名一致，否则 `docker push` 会报 `denied` 或 `repository does not exist`。

### 5.2 构建带命名空间的镜像

```bash
docker build -t <用户名>/kavita-custom:1.0.0.0 .
```

也可以先构建本地短名，再打标签：

```bash
docker build -t kavita-custom:1.0.0.0 .
docker tag kavita-custom:1.0.0.0 <用户名>/kavita-custom:1.0.0.0
```

### 5.3 登录与推送

```bash
docker login
docker push <用户名>/kavita-custom:1.0.0.0
```

如需同时维护 `latest`：

```bash
docker tag <用户名>/kavita-custom:1.0.0.0 <用户名>/kavita-custom:latest
docker push <用户名>/kavita-custom:latest
```

建议以版本号 tag 为准，`latest` 仅作便捷别名；回退时依赖具体版本 tag。

### 5.4 验证

推送后在目标服务器拉取：

```bash
docker pull <用户名>/kavita-custom:1.0.0.0
docker images <用户名>/kavita-custom
docker inspect --format '{{.Config.Labels}}' <用户名>/kavita-custom:1.0.0.0
```

运行验证：

```bash
docker run --rm -d --name kavita-verify -p 5055:5000 <用户名>/kavita-custom:1.0.0.0
sleep 20 && curl -fsS -o /dev/null -w '%{http_code}\n' http://localhost:5055/api/health
docker rm -f kavita-verify
```

### 5.5 私有仓库

把上述地址换成私有仓库域名即可，例如 `registry.example.com/library/kavita-custom:1.0.0.0`；推送前需 `docker login registry.example.com`。使用 `docker-compose.yml` 部署时，把 `image` 改为该地址，并保证目标机已登录仓库。

## 6. 产物与目录

| 构建方式 | 产物 | 位置 |
| --- | --- | --- |
| `build-custom.sh` | 自包含发布包 | `../_output/kavita-<RID>.tar.gz`，解包后为 `Kavita/` |
| `dotnet publish` 直接调用 | 发布目录 | 由 `-o` 指定，脚本默认 `../_output/<RID>/Kavita/` |
| `docker build` | 本地镜像 | `docker images` 中的 `kavita-custom:1.0.0.0` |

仓库内不应出现 `bin/`、`obj/`、`UI/Web/dist`、`Kavita.Server/wwwroot` 的构建残留；这些路径均已在 `.gitignore` 与 `.dockerignore` 中排除。若 `git status` 出现此类文件，说明构建脚本被改动过，需检查输出路径。

## 相关文档

- [快速开始](QUICKSTART.md) — 从零部署与首次验证
- [配置参考](CONFIGURATION.md) — 运行参数与侧车字段
- [运维手册](OPERATIONS.md) — 升级、回退、备份
- [常见问题](FAQ.md) — 构建失败与缓存问题
- [变更日志](../CHANGELOG.md) — 构建方式的历史改动
