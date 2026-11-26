# Kavita Custom

> 基于 Kavita v0.9.1.4 的中文定制分叉。当前版本：**Kavita Custom v1.0.0.0（上游 0.9.1.4）**。
> 本仓库由 Rex 维护，不是 Kareadita 官方发布。上游项目：<https://github.com/Kareadita/Kavita>

Kavita Custom 保留 Kavita 的服务端与阅读器能力，针对中文漫画、单行本与 CBZ 库增加了定制库类型、侧车元数据、中文语言包，以及若干阅读与展示细节优化。

## 核心能力

- **MangaCustom 库类型**：界面显示为 `Manga (Custom By Rex)`，按 Manga 规则解析文件名，同时启用本分叉的元数据与阅读增强。
- **series.json 侧车**：把系列级元数据写在系列目录的 `series.json` 中，优先级高于 CBZ 内的 `ComicInfo.xml` 与文件名推断；`seriesGroup` 决定整个系列归入哪些合集。
- **封面侧车**：系列目录中的 `cover.jpg/png/webp` 或 `folder.jpg/png/webp` 作为系列封面，且不再被当作待解析的漫画文件。
- **中文语言包**：内置 `zh_custom`，覆盖前端界面与后端提示消息；语言列表显示为 `Chinese (Custom by Rex)`。
- **阅读体验**：单话卷卡可直达话详情页；系列/卷/话详情页提供返回按钮；类型与标签完整展示；外部链接优先使用本地站点图标并按站点分组。
- **明确的版本口径**：系统页显示 `Kavita Custom v1.0.0.0 (上游 0.9.1.4)`；程序集版本仍固定在上游版本，以免迁移机制误判。

完整说明见 [定制功能与使用指南](docs/FEATURES.md)。

## 快速开始

### 容器部署（推荐）

仓库只保存源码，**不包含任何发布压缩包**。Dockerfile 采用多阶段构建，在镜像内完成前端与后端编译，产物直接进入运行镜像；仅支持 `linux/amd64`。

```bash
# 本地源码构建
docker build -t kavita-custom:1.0.0.0 .

# 或直接拉取 GitHub 源码构建（无需先克隆）
docker build -t kavita-custom:1.0.0.0 https://github.com/RexLee0929/KavitaCustom.git#main
```

仓库根目录提供两份 compose，按场景二选一：

| 文件 | 适用场景 | 命令 |
| --- | --- | --- |
| `docker-compose.yml` | 从源码构建并运行，适合首次部署或源码有改动 | `docker compose up -d --build` |
| `docker-compose.reference.yml` | 镜像已存在（本地构建、`docker load` 或私有仓库），只启动容器 | `docker compose -f docker-compose.reference.yml up -d` |

使用前先修改 compose 中的挂载路径：`docker-compose.yml` 改 `volumes` 第一行；参考配置还需按需修改 `image` 名与两个宿主机路径。

容器内固定路径与端口：

| 容器内路径/端口 | 用途 |
| --- | --- |
| `/comics` | 漫画库根目录，对应宿主机漫画目录 |
| `/kavita/config` | 配置、数据库、备份与日志，必须持久化 |
| `5000` | Web 服务端口 |

不使用 compose 时，可直接运行容器（路径请替换为实际绝对路径）：

```bash
docker run -d --name kavita \
  --restart unless-stopped \
  -p 5000:5000 \
  -v D:/comics:/comics \
  -v D:/docker/kavita/config:/kavita/config \
  -e TZ=Asia/Shanghai \
  kavita-custom:1.0.0.0
```

Windows 主机请使用 `D:/...` 形式的绝对路径；`/your/path/to/comics` 仅为占位符。Bash/WSL 下可用 `$PWD/config`，PowerShell 请写成实际绝对路径。端口冲突时修改映射左侧，例如 `"5055:5000"`，容器内始终是 `5000`。

容器首次启动时，若 `/kavita/config` 为空，会从镜像内的 `/tmp/config/appsettings.json` 生成配置。数据库、设置与缓存均位于挂载目录，升级或回退前请备份该目录。容器以 root 运行，挂载目录无需预先调整属主；配置目录建议放在 SSD 上。

常用运维命令：

```bash
docker compose logs -f          # 查看日志
docker compose down             # 停止容器，配置与数据库保留在 ./config
docker compose up -d --build    # 源码改动后重建并启动
```

部署后访问 `http://localhost:5000`，新建 `Manga (Custom By Rex)` 库并指向 `/comics`，再按 [定制功能与使用指南](docs/FEATURES.md) 放置 `series.json` 与封面侧车、执行扫描并验证效果。

### 从源码构建发布包

需要 .NET 10 SDK、Node 24。在仓库根目录执行：

```bash
bash build-custom.sh linux-x64     # 也可指定 win-x64 等 RID
```

前端依赖缺失时脚本会自动执行 `npm ci --legacy-peer-deps`；已有 `UI/Web/node_modules` 则直接复用。产物写到**仓库外**的 `../_output/kavita-linux-x64.tar.gz`（仓库内不产生构建产物）。详细步骤见 [构建与部署指南](docs/BUILD.md)。

## 文档索引

- [定制功能与使用指南](docs/FEATURES.md) — 库类型、侧车文件、合集、单卷行为、界面与语言包。
- [构建与部署指南](docs/BUILD.md) — 源码构建、Docker 镜像、运行参数与升级注意事项。
- [变更日志](CHANGELOG.md) — 分叉版本 `1.0.0.0` 的改动记录与提交依据。

## 版本与升级

- 用户可见版本来自 `BuildInfo.DisplayVersion`，格式为 `Kavita Custom v{ForkVersion} (上游 {UpstreamVersion})`。
- `AssemblyVersion` 保持 `0.9.1.4`，因为它参与数据库迁移版本判断；重新基于新上游版本变基时，需要同时更新 `BuildInfo.UpstreamVersion` 与程序集版本。
- 分叉版本号的第 3 位用于上游变基，第 4 位用于分叉自身修改，前两位保留给主版本里程碑。
- 本分叉为 `Library` 表新增了两列；数据库迁移对已有库写入默认值 `false`。从旧配置升级后，请在库设置中确认「继承网络链接与外部 ID」「单卷卷卡直达话页面」两个开关是否符合预期。
- 当前构建与镜像仅覆盖 `linux-x64`，尚未验证其他平台。

## 与上游的关系及许可

本分叉基于 Kavita v0.9.1.4，沿用上游的 **GPL-3.0** 许可与 `LICENSE` 文件。上游功能与使用文档请参考 [Kavita Wiki](https://wiki.kavitareader.com/)。本分叉的定制问题请在本仓库内反馈；上游 Bug 请提交至 Kareadita/Kavita。
