# 构建与部署指南

本文记录 Kavita Custom v1.0.0.0 的构建方式。Docker 镜像固定为 **linux/amd64**；本地发布脚本可指定其他 RID（如 `win-x64`）。

仓库只包含源码：不存放发布压缩包、不存放 `node_modules`、`wwwroot`、`_output` 等构建产物。

## 1. 环境要求

| 组件 | 要求 | 说明 |
| --- | --- | --- |
| .NET SDK | 10.x | `global.json` 指定 `10.0.0`，`rollForward: latestMajor`。 |
| Node.js | 24.x | 前端使用 Angular 22，需要 Node 24。 |
| npm 依赖 | 自动安装 | `build-custom.sh` 在 `UI/Web/node_modules` 缺失时自动执行 `npm ci --legacy-peer-deps`。 |
| Bash | 任意现代版本 | 构建脚本为 Bash 脚本。 |
| Docker | 可选 | 用于构建/运行容器镜像，镜像内自带上述工具链。 |

## 2. 从源码构建发布包

在仓库根目录执行：

```bash
bash build-custom.sh linux-x64     # 省略参数时默认 linux-x64
```

脚本流程：

1. 若 `UI/Web/node_modules` 不存在，执行 `npm ci --legacy-peer-deps`；存在则直接复用（避免本机安全删除钩子拦截批量删除）。
2. 在 `UI/Web/` 执行 `npm run prod`（含语言缓存预处理与压缩）。
3. 将 `UI/Web/dist/browser/*` 覆盖复制到 `Kavita.Server/wwwroot/`。
4. `dotnet publish Kavita.Server -c Release -r linux-x64 --self-contained`，输出到**仓库外**的 `../_output/linux-x64/Kavita/`。
5. 删除 `BuildHost-net472`、`BuildHost-netcore`、`config/cache-long`，复制 `INSTALL.txt` 与 `LICENSE`，把 `Kavita.Server` 改名为 `Kavita`（Windows 产物为 `Kavita.exe`），并生成 `config/appsettings-init.json`。
6. 打包为 `../_output/kavita-linux-x64.tar.gz`。

发布包顶层为 `Kavita/`，包含可执行文件、程序集、`wwwroot/`、`I18N/`、`EmailTemplates/` 与 `config/appsettings-init.json`。

> 上游自带的 `build.sh` 仍保留，差异在于它会无条件执行 `npm ci` 并把 `_output` 放在仓库内；日常使用 `build-custom.sh`。

## 3. 构建 Docker 镜像（从源码构建）

仓库根目录的 `Dockerfile` 是**多阶段源码构建**，不需要预先准备发布包：

| 阶段 | 基础镜像 | 作用 |
| --- | --- | --- |
| `web` | `node:24-bookworm-slim` | `npm ci` + `npm run prod` 生成前端产物 |
| `build` | `mcr.microsoft.com/dotnet/sdk:10.0` | `dotnet publish -r linux-x64 --self-contained` |
| runtime | `ubuntu:noble` | 安装 `libicu-dev`、`libgdiplus`、`curl`、`tzdata`、`libjemalloc2`，拷贝发布产物与 `wwwroot` |

构建方式二选一：

```bash
# 本地源码
docker build -t kavita-custom:1.0.0.0 .

# 直接拉取 GitHub 源码（Docker 会把仓库作为构建上下文检出）
docker build -t kavita-custom:1.0.0.0 https://github.com/RexLee0929/KavitaCustom.git#main
```

`.dockerignore` 排除了 `.git`、`node_modules`、`dist`、`wwwroot`、`_output`、`bin`/`obj`、`/config` 与 `*.db*` 等文件，确保 compose 生成的配置和数据库不会进入构建上下文或提交到仓库。

镜像要点：

- 监听端口 `5000`，提供 `/api/health` 健康检查。
- 默认 `TZ=UTC`，可通过 `-e TZ=Asia/Shanghai` 覆盖。
- 启动时若 `/kavita/config/appsettings.json` 不存在，会从镜像内 `/tmp/config/appsettings.json` 复制生成。
- 入口脚本会尝试用 `libjemalloc` 作为内存分配器；找不到时仅打印提示，不阻断启动。

## 4. 运行容器

容器固定使用 `/comics`（漫画库根目录）、`/kavita/config`（配置、数据库与日志）和端口 `5000`。

不使用 compose 时：

```bash
docker run -d --name kavita \
  --restart unless-stopped \
  -p 5000:5000 \
  -v D:/comics:/comics \
  -v D:/docker/kavita/config:/kavita/config \
  -e TZ=Asia/Shanghai \
  kavita-custom:1.0.0.0
```

Windows 主机请使用 `D:/...` 形式的绝对路径；Bash/WSL 可用 `$PWD/config`，PowerShell 请写实际路径。端口冲突时修改映射左侧（如 `"5055:5000"`），容器内始终为 `5000`。

仓库根目录提供两份 compose，按场景二选一：

| 文件 | 用途 | 命令 |
| --- | --- | --- |
| `docker-compose.yml` | 从源码构建并运行，适合首次部署或源码改动后 | `docker compose up -d --build` |
| `docker-compose.reference.yml` | 镜像已存在时只启动容器 | `docker compose -f docker-compose.reference.yml up -d` |

启动前需修改挂载路径：`docker-compose.yml` 改 `volumes` 第一行；参考配置还需按需修改 `image` 名与两个宿主机路径。容器以 root 运行，挂载目录无需预先调整属主；配置目录建议放在 SSD 上。

常用运维命令（默认 `docker-compose.yml`）：

```bash
docker compose logs -f
docker compose down
docker compose up -d --build
```

首次登录后，按 [定制功能与使用指南](FEATURES.md) 新建 `Manga (Custom By Rex)` 库并指向 `/comics`，再执行扫描。

## 5. 升级与回退

1. 升级前停止容器并备份整个 `/kavita/config` 目录。
2. 拉取新源码后重新 `docker build` / `docker compose up -d --build`，沿用原配置目录启动。
3. 本分叉为 `Library` 表新增了两列；迁移对已有库写入 `false`。升级后进入每个媒体的库设置，确认「继承网络链接与外部 ID」「单卷卷卡直达话页面」两个开关。
4. 从本分叉回退到上游官方镜像前，同样先备份配置目录。新增列对上游版本的兼容性未经验证，不建议直接共用同一配置目录。
5. 重新基于新上游版本变基时，需要同时更新 `BuildInfo.UpstreamVersion`、`Kavita.Common.csproj` 的 `AssemblyVersion`、前端/后端语言包与相关穷举分支。`ForkVersion` 第 3 位随上游变基递增，第 4 位用于分叉自身改动。

## 6. 常见问题

- **前端构建报缺少依赖**：执行 `bash build-custom.sh` 会自动安装；也可手动在 `UI/Web/` 下 `npm ci --legacy-peer-deps`。
- **Docker 构建很慢**：首次需要拉取 SDK 与 npm 依赖；再次构建会复用依赖层缓存。源码改动只影响 `COPY` 之后的层。
- **更新了源码但界面未变**：确认 `UI/Web/dist/browser` 已重新生成并复制到 `Kavita.Server/wwwroot`（`build-custom.sh` 会自动做）。
- **系统页版本仍是上游号**：确认构建使用的是本分叉源码，`BuildInfo.DisplayVersion` 应显示 `Kavita Custom v1.0.0.0 (上游 0.9.1.4)`。
