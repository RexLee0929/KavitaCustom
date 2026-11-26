# 运维手册

适用版本：Kavita Custom v1.0.0.0（上游 Kavita v0.9.1.4）
读者：负责长期运行、备份、升级与故障处理的管理员

本文覆盖容器部署后的日常维护。首次部署见 [快速开始](QUICKSTART.md)；参数含义见 [配置参考](CONFIGURATION.md)；按现象排查见 [常见问题](FAQ.md)。

## 目录

1. [目录与数据](#1-目录与数据)
2. [首次初始化](#2-首次初始化)
3. [日常运维命令](#3-日常运维命令)
4. [备份与恢复](#4-备份与恢复)
5. [升级](#5-升级)
6. [回退](#6-回退)
7. [日志与健康检查](#7-日志与健康检查)
8. [安全建议](#8-安全建议)

## 1. 目录与数据

| 宿主机路径 | 容器内路径 | 内容 | 是否必须备份 |
| --- | --- | --- | --- |
| `/opt/kavita/comics` | `/comics` | 漫画文件（CBZ、图片目录、侧车） | 建议单独备份 |
| `/opt/kavita/config` | `/kavita/config` | 配置、数据库、封面、缓存、日志、备份 | **必须** |

`/kavita/config` 下的子目录由程序启动时自动创建：

| 子目录 | 内容 |
| --- | --- |
| `appsettings.json` | 全局配置，首次启动自动生成 |
| `kavita.db` | SQLite 数据库，含用户、库、系列、阅读进度 |
| `covers/` | 生成的系列/卷封面缩略图 |
| `cache/`、`cache-long/` | 扫描与图像缓存，可重建 |
| `logs/` | 应用日志 |
| `backups/` | 应用内触发的数据库备份 |
| `bookmarks/`、`themes/`、`favicons/`、`fonts/`、`templates/`、`images/` | 书签、主题、站点图标、字体、邮件模板、发布商图片 |

`covers/`、`cache/`、`cache-long/` 属于可再生数据：删除后重新扫描即可重建，代价是首次访问变慢。`kavita.db` 与 `appsettings.json` 不可再生。

## 2. 首次初始化

1. 浏览器访问 `http://<服务器IP>:5000`，创建管理员账号。
2. 进入「系统设置」确认版本显示为 `Kavita Custom v1.0.0.0 (上游 0.9.1.4)`。
3. 新建媒体库，类型选 `Manga (Custom By Rex)`，目录填 `/comics`。
4. 确认库设置中两个定制开关的实际状态，见 [配置参考 · 默认值与升级差异](CONFIGURATION.md#21-默认值与升级差异)。
5. 执行首次扫描，按 [定制功能说明 · 验证清单](FEATURES.md#9-验证清单) 逐项核对。

## 3. 日常运维命令

compose 只负责启动容器，不参与镜像构建，因此命令中不出现 `--build`。

| 操作 | 命令 |
| --- | --- |
| 启动 | `docker compose up -d` |
| 停止 | `docker compose down` |
| 重启 | `docker compose restart` |
| 查看状态与健康 | `docker compose ps` |
| 跟踪日志 | `docker compose logs -f --tail=200` |
| 进入容器 | `docker compose exec kavita bash` |
| 查看资源占用 | `docker stats kavita` |

不使用 compose 时，把上述命令替换为 `docker start kavita`、`docker stop kavita`、`docker restart kavita`、`docker logs -f kavita`、`docker exec -it kavita bash`。

## 4. 备份与恢复

### 4.1 备份

先停容器，保证 SQLite 没有写入中的事务：

```bash
cd /opt/kavita-src/KavitaCustom
docker compose down
sudo tar -czf /var/backups/kavita-config-$(date +%F).tar.gz -C /opt/kavita config
docker compose up -d
```

验证备份内容：

```bash
tar -tzf /var/backups/kavita-config-$(date +%F).tar.gz | head -20
```

预期：能看到 `config/appsettings.json` 与 `config/kavita.db`。备份文件应转移到另一台机器或对象存储，不要与源目录放在同一块盘上。

也可以在应用内「系统设置」触发数据库备份，产物写入 `config/backups/`；该方式只覆盖数据库，不含 `appsettings.json` 与封面，不能替代整目录备份。

### 4.2 恢复

```bash
cd /opt/kavita-src/KavitaCustom
docker compose down
sudo mv /opt/kavita/config /opt/kavita/config.broken
sudo mkdir -p /opt/kavita/config
sudo tar -xzf /var/backups/kavita-config-2026-11-26.tar.gz -C /opt/kavita
docker compose up -d
```

确认正常后，再删除 `config.broken`。若恢复后版本低于备份时的版本，数据库结构可能已升级，需使用同版本或更高版本镜像启动；跨版本恢复的兼容性未经验证。

### 4.3 迁移到新主机

1. 新主机按 [快速开始](QUICKSTART.md) 完成环境准备与镜像构建。
2. 拷贝漫画目录与配置文件到相同路径。
3. 启动容器，确认版本与库列表一致。
4. 若路径变化，进入每个库的设置修正文件夹路径后重新扫描。

## 5. 升级

升级指获取新源码或新镜像后替换容器，配置目录沿用不变。

```bash
cd /opt/kavita-src/KavitaCustom
docker compose down

# 1. 备份
sudo tar -czf /var/backups/kavita-config-$(date +%F).tar.gz -C /opt/kavita config

# 2. 保留当前镜像，便于回退
docker tag kavita-custom:1.0.0.0 kavita-custom:rollback-$(date +%Y%m%d)

# 3. 更新源码并重新构建
git checkout main
git pull --ff-only
docker build -t kavita-custom:1.0.0.0 .

# 4. 启动
docker compose up -d
docker compose ps
```

升级后必查两项：

1. 系统页版本号是否为预期版本。
2. 进入每个既有媒体库的库设置，确认「继承网络链接与外部 ID」「单卷卷卡直达话页面」两个开关。数据库迁移对存量库写入 `false`，升级后实际处于关闭状态，需要按需重新开启。

镜像使用固定 tag（如 `1.0.0.0`）时，重新构建会覆盖同名 tag；回退依赖第 2 步保留的 `rollback-*` tag。

## 6. 回退

### 6.1 回退容器版本

```bash
cd /opt/kavita-src/KavitaCustom
docker compose down
docker tag kavita-custom:rollback-20261126 kavita-custom:1.0.0.0
docker compose up -d
```

镜像回退不会自动回退数据库结构。若新版本已执行迁移，旧版本可能无法识别新结构；此时同时恢复升级前的配置备份：

```bash
docker compose down
sudo mv /opt/kavita/config /opt/kavita/config.failed
sudo mkdir -p /opt/kavita/config
sudo tar -xzf /var/backups/kavita-config-2026-11-26.tar.gz -C /opt/kavita
docker compose up -d
```

### 6.2 回退到上游官方镜像

本分叉为 `Library` 表新增了两列，上游版本不识别这两列。回退前必须备份配置目录，并建议使用**独立的新配置目录**启动上游镜像，不要与原配置目录共用：

```bash
docker run -d --name kavita-upstream \
  -p 5055:5000 \
  -v /opt/kavita/comics:/comics \
  -v /opt/kavita/config-upstream:/kavita/config \
  kareadita/kavita:0.9.1.4
```

确认上游可以正常建库后，再决定是否迁移数据。直接把分叉的配置目录挂给上游镜像属于未验证用法。

## 7. 日志与健康检查

### 7.1 容器日志

```bash
docker compose logs -f --tail=200
docker compose logs --since 30m kavita
```

容器日志默认由 Docker 的 json-file 驱动保存，长期运行会持续增长。可在 compose 中增加日志上限（修改后需 `docker compose up -d` 重建容器）：

```yaml
    logging:
      driver: json-file
      options:
        max-size: "10m"
        max-file: "3"
```

### 7.2 应用日志

应用自身日志位于 `config/logs/`。排查扫描、元数据、任务调度问题时优先看这里，容器标准输出只保留启动与严重错误。

### 7.3 健康检查

镜像内置健康检查，每 30 秒请求一次 `/api/health`：

```bash
docker inspect --format '{{.State.Health.Status}}' kavita
curl -fsS -o /dev/null -w '%{http_code}\n' http://localhost:5000/api/health
```

预期：`healthy` 与 `200`。启动后 30 秒内为 `starting` 属正常；持续 `unhealthy` 时先看容器日志是否已完成配置复制与数据库迁移。

## 8. 安全建议

- **不要直接把 5000 端口暴露到公网**。使用 Nginx、Caddy 等反向代理终止 TLS，只对外开放 443。
- 反向代理需放行大文件与长连接，否则封面与阅读器请求会中断；同时确认 `X-Forwarded-Proto` 等头部正确传递。
- 容器以 root 运行，且不支持 `PUID`/`PGID`。挂载目录应限制为专用目录，不要挂载 `/`、`/home` 等系统路径。
- 配置文件包含数据库路径与密钥类信息，备份文件应加密存放，权限设为仅管理员可读。
- 定期检查镜像来源：只使用自己构建或可信仓库的镜像，拉取后可用 `docker history` 确认基础镜像。
- 升级前保留至少一份可用的配置备份与一个旧版本镜像 tag，避免同时失去回滚能力。

## 相关文档

- [快速开始](QUICKSTART.md) — 首次部署
- [配置参考](CONFIGURATION.md) — 路径、端口、环境变量
- [构建指南](BUILD.md) — 构建与镜像发布
- [定制功能说明](FEATURES.md) — 升级后需要复查的行为
- [常见问题](FAQ.md) — 故障排查
