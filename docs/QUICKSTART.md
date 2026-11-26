# 快速开始

适用版本：Kavita Custom v1.0.0.0（上游 Kavita v0.9.1.4）
适用环境：Ubuntu 24.04 LTS、Bash、具备 `sudo` 权限的普通用户
目标：在一台新主机上完成镜像构建、容器启动与首次访问验证

本文只覆盖从零到可访问的最短路径，每一步都给出前置条件、命令与预期结果。参数含义见 [配置参考](CONFIGURATION.md)，构建细节见 [构建指南](BUILD.md)，长期维护见 [运维手册](OPERATIONS.md)。

## 目录

1. [准备工作](#1-准备工作)
2. [获取源码](#2-获取源码)
3. [构建镜像](#3-构建镜像)
4. [运行容器](#4-运行容器)
5. [改用 Docker Compose](#5-改用-docker-compose)
6. [初始化与验证](#6-初始化与验证)
7. [可选：推送到 Docker Hub](#7-可选推送到-docker-hub)

## 1. 准备工作

### 1.1 安装基础工具

确认系统版本，然后安装 git、curl 与 Docker Engine（含 Compose 插件）：

```bash
lsb_release -ds
sudo apt update
sudo apt install -y git curl ca-certificates
curl -fsSL https://get.docker.com | sudo sh
sudo systemctl enable --now docker
sudo usermod -aG docker "$USER"
```

`usermod` 只对新会话生效，**必须注销后重新登录**（或执行 `newgrp docker`）。随后验证：

```bash
git --version
docker version --format '{{.Server.Version}}'
docker compose version
```

预期：三条命令均输出版本号。若 `docker` 报 `permission denied while trying to connect to the Docker daemon socket`，说明用户组尚未生效，重新登录即可。

> 网络受限环境可先为 Docker 配置镜像加速器，再执行后续步骤。加速器地址由你的网络环境提供，本文不指定。

### 1.2 创建宿主机目录

漫画库与持久化配置分开存放，配置目录不要放在容器内或临时目录：

```bash
sudo mkdir -p /opt/kavita/comics /opt/kavita/config
```

容器以 root 运行，目录属主无需预先调整。若要往 `/opt/kavita/comics` 拷贝文件，可把自己的账号加为属主：

```bash
sudo chown -R "$USER":"$USER" /opt/kavita/comics
```

### 1.3 放行端口

若启用了 UFW：

```bash
sudo ufw allow 5000/tcp
sudo ufw status
```

预期：规则列表中出现 `5000/tcp ALLOW`。未启用 UFW 时跳过此步。

## 2. 获取源码

首次部署：

```bash
cd /opt
sudo mkdir -p kavita-src && sudo chown "$USER":"$USER" kavita-src
git clone https://github.com/RexLee0929/KavitaCustom.git /opt/kavita-src/KavitaCustom
cd /opt/kavita-src/KavitaCustom
```

已有仓库更新到最新：

```bash
cd /opt/kavita-src/KavitaCustom
git checkout main
git pull --ff-only
```

预期：`git log -1 --oneline` 能显示最新提交；`ls Dockerfile docker-compose.yml` 均存在。

`--ff-only` 在本地有分叉提交时会失败而非产生合并提交。若本地有未提交改动，先 `git stash` 或提交后再拉取。

## 3. 构建镜像

在仓库根目录执行，最后的 `.` 表示以当前目录为构建上下文：

```bash
docker build -t kavita-custom:1.0.0.0 .
```

预期：末尾输出 `naming to docker.io/library/kavita-custom:1.0.0.0`，退出码为 0。

构建过程分三个阶段，首次执行需要下载基础镜像与 npm 依赖，耗时取决于网络：

| 阶段 | 基础镜像 | 作用 |
| --- | --- | --- |
| `web` | `node:24-bookworm-slim` | 安装前端依赖并生成 Angular 产物 |
| `build` | `mcr.microsoft.com/dotnet/sdk:10.0` | 发布自包含 `linux-x64` 后端 |
| 运行时 | `ubuntu:noble` | 安装运行时依赖，拷贝后端产物与 `wwwroot` |

确认镜像已生成：

```bash
docker images kavita-custom
```

预期：列表中出现 `kavita-custom  1.0.0.0`，大小约数百 MB。

以下两种情况需要强制重建：

```bash
# 依赖清单或基础镜像已更新，但缓存未失效
docker build --no-cache -t kavita-custom:1.0.0.0 .

# 本地没有源码，直接由 Docker 拉取仓库构建
docker build -t kavita-custom:1.0.0.0 https://github.com/RexLee0929/KavitaCustom.git#main
```

镜像固定为 `linux/amd64`。在 ARM 主机上构建需要 QEMU 模拟，速度很慢，不建议作为常规部署方式。

## 4. 运行容器

用 1.2 创建的目录启动容器：

```bash
docker run -d --name kavita \
  --restart unless-stopped \
  -p 5000:5000 \
  -v /opt/kavita/comics:/comics \
  -v /opt/kavita/config:/kavita/config \
  -e TZ=Asia/Shanghai \
  kavita-custom:1.0.0.0
```

预期：输出一长串容器 ID。

确认容器在运行，并等待健康检查通过（启动阶段有 30 秒宽限期）：

```bash
docker ps --filter name=kavita
curl -fsS -o /dev/null -w '%{http_code}\n' http://localhost:5000/api/health
```

预期：`docker ps` 中状态为 `Up ... (healthy)` 或 `Up ... (health: starting)`；`curl` 返回 `200`。刚启动时若返回非 200，等待 30 秒后重试。

查看日志：

```bash
docker logs -f kavita
```

预期：出现 `Starting Kavita` 与监听 `5000` 的日志。首次启动且配置目录为空时，入口脚本会把镜像内的 `/tmp/config/appsettings.json` 复制到 `/kavita/config/`，日志中可见 `Copy completed successfully`。

说明：

- 宿主机路径必须是绝对路径；更换路径时同时修改 `-v` 左侧，右侧固定为 `/comics` 与 `/kavita/config`。
- 端口冲突时只改左侧，例如 `-p 5055:5000`，容器内始终监听 `5000`。
- 升级或回退前先备份 `/opt/kavita/config`，数据库与设置都在其中。
- 容器内没有 PUID/PGID 支持，入口脚本中的相关逻辑已被上游注释，容器固定以 root 运行。

## 5. 改用 Docker Compose

仓库只提供一份 `docker-compose.yml`，它**只负责启动容器，不参与镜像构建**。镜像来自第 3 步的本地构建，或从镜像仓库拉取，因此 compose 命令不带 `--build`。

先确认镜像已存在：

```bash
docker images kavita-custom
```

再核对 `docker-compose.yml` 中两处与实际环境一致：

```yaml
services:
  kavita:
    image: kavita-custom:1.0.0.0        # 与本地镜像名一致，或改为镜像仓库地址
    volumes:
      - /opt/kavita/comics:/comics      # 宿主机漫画目录
      - /opt/kavita/config:/kavita/config
```

若第 4 步已用同名容器启动，先删除旧容器：compose 复用同一容器名与端口，直接启动会冲突。

```bash
docker rm -f kavita
```

启动并验证：

```bash
cd /opt/kavita-src/KavitaCustom
docker compose up -d
docker compose ps
docker compose logs -f
```

预期：`docker compose ps` 中 `kavita` 状态为 `running`，健康状态最终为 `healthy`。配置目录与第 4 步相同，切换后原有账号、库与扫描记录都保留。

停止容器（配置与数据库保留）：

```bash
docker compose down
```

源码或 Dockerfile 有改动时，先回到第 3 步重新 `docker build`，再执行 `docker compose up -d`；compose 发现镜像 ID 变化会自动重建容器。

## 6. 初始化与验证

浏览器访问 `http://<服务器IP>:5000`，按提示创建管理员账号。随后逐项确认：

| 检查项 | 预期结果 |
| --- | --- |
| 系统页版本 | 显示 `Kavita Custom v1.0.0.0 (上游 0.9.1.4)` |
| 媒体库类型 | 下拉列表中存在 `Manga (Custom By Rex)` |
| 新建媒体库 | 库目录填 `/comics`，文件类型默认勾选 Archive 与 Images |
| 中文界面 | 用户设置中可选择 `Chinese (Custom by Rex)` |
| 扫描 | 扫描完成且无「无法解析」报错 |

建库与侧车配置的完整步骤见 [配置参考](CONFIGURATION.md)；扫描后各项增强行为的判定标准见 [定制功能说明](FEATURES.md#9-验证清单)。

## 7. 可选：推送到 Docker Hub

前提：Docker Hub 上已创建 `<用户名>/kavita-custom` 仓库，且当前账号有推送权限。

```bash
docker login
docker tag kavita-custom:1.0.0.0 <用户名>/kavita-custom:1.0.0.0
docker push <用户名>/kavita-custom:1.0.0.0
```

需要同时维护 `latest` 时：

```bash
docker tag kavita-custom:1.0.0.0 <用户名>/kavita-custom:latest
docker push <用户名>/kavita-custom:latest
```

在目标服务器验证：

```bash
docker pull <用户名>/kavita-custom:1.0.0.0
```

镜像命名规则、私有仓库与多机分发见 [构建指南 · 发布镜像](BUILD.md#5-发布镜像到-docker-hub)。

## 下一步

- 调整库开关、编写 `series.json`、放置封面侧车：[配置参考](CONFIGURATION.md)
- 了解单卷继承、合集归属、界面增强的判定规则：[定制功能说明](FEATURES.md)
- 备份、升级、回退与日志排查：[运维手册](OPERATIONS.md)
- 遇到报错先查：[常见问题](FAQ.md)

## 相关文档

- [文档目录](README.md)
- [配置参考](CONFIGURATION.md)
- [构建指南](BUILD.md)
- [运维手册](OPERATIONS.md)
- [常见问题](FAQ.md)
