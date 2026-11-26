# 常见问题

适用版本：Kavita Custom v1.0.0.0（上游 Kavita v0.9.1.4）
读者：部署或使用过程中遇到具体报错、需要快速定位的人

每个条目按「现象 → 原因 → 处理」组织。问题不在本文覆盖范围内时，先看容器日志 `docker compose logs -f --tail=200` 与应用日志 `config/logs/`，再对照 [配置参考](CONFIGURATION.md) 的生效条件。

## 目录

1. [部署与镜像](#1-部署与镜像)
2. [扫描与元数据](#2-扫描与元数据)
3. [界面与语言](#3-界面与语言)
4. [版本与升级](#4-版本与升级)
5. [构建与发布](#5-构建与发布)

## 1. 部署与镜像

### 1.1 容器启动后立即退出

**现象**：`docker compose ps` 显示 `Exited (1)` 或 `Restarting`。

**原因**：配置目录不可写、镜像架构不匹配、或数据库文件损坏。

**处理**：

```bash
docker compose logs --tail=100 kavita
```

- 日志出现 `Copy failed, check folder permissions`：确认 `/opt/kavita/config` 存在且可写。
- 日志出现 `exec format error`：镜像架构与主机不符，见 1.7。
- 日志出现 SQLite 相关错误：从备份恢复配置目录，见 [运维手册 · 恢复](OPERATIONS.md#42-恢复)。

### 1.2 浏览器打不开 5000 端口

**现象**：`curl http://localhost:5000` 无响应或 `Connection refused`。

**原因**：容器未运行、端口映射错误、或服务仍在启动。

**处理**：

```bash
docker compose ps
docker port kavita
curl -v http://localhost:5000/api/health
```

容器状态为 `Up` 但端口无响应时，等待 30 秒启动宽限期结束再看日志；仍无响应则检查 `appsettings.json` 中的端口是否被改动。

### 1.3 局域网或外网访问不了

**现象**：服务器本机 `curl` 正常，其他机器打不开。

**原因**：防火墙未放行、或只监听了回环地址。

**处理**：确认 UFW 规则 `sudo ufw status`；云主机还需在安全组放行对应端口。使用反向代理时，检查代理是否监听在 `0.0.0.0` 并正确转发到 `127.0.0.1:5000`。

### 1.4 端口已被占用

**现象**：`docker compose up -d` 报 `bind: address already in use`。

**处理**：修改 compose 中的端口映射左侧，例如 `"5055:5000"`，容器内始终为 `5000`：

```bash
sudo ss -lptn 'sport = :5000'
```

### 1.5 提示 permission denied 连接 docker.sock

**现象**：普通用户执行 `docker` 命令报 `permission denied while trying to connect to the Docker daemon socket`。

**原因**：用户组变更未生效。

**处理**：注销后重新登录，或临时执行 `newgrp docker`。不要用 `sudo` 绕过，否则生成的挂载文件属主会变成 root。

### 1.6 重建容器后数据丢失

**现象**：`docker compose down` 后再启动，账号、库、进度全没了。

**原因**：没有挂载 `/kavita/config`，数据写进了容器可写层。

**处理**：在 compose 中补上 `- /opt/kavita/config:/kavita/config`，重新初始化。已丢失的数据只能从备份恢复。

### 1.7 ARM 主机上镜像无法运行

**现象**：`standard_init_linux.go: exec user process caused: exec format error`。

**原因**：镜像只构建 `linux/amd64`。

**处理**：在 x86 主机上构建并推送到仓库，ARM 主机拉取时通过 `platform: linux/amd64` 走模拟运行（性能较差），或自行修改 Dockerfile 的 RID 与基础镜像重新构建。

## 2. 扫描与元数据

### 2.1 series.json 完全不生效

**原因**（按概率排序）：

1. 库类型不是 `Manga (Custom By Rex)`。
2. 文件名不是 `series.json`，或不在系列目录下。
3. JSON 语法错误导致整个文件被忽略。

**处理**：确认库类型；确认文件与 CBZ 同级；用 `python3 -m json.tool series.json` 校验语法（该命令不接受注释，仅用于定位结构错误）。完整规则见 [配置参考 · series.json](CONFIGURATION.md#3-seriesjson-系列侧车)。

### 2.2 侧车只有部分字段生效

**原因**：字段类型不符或取值越界，例如 `releaseYear` 超出 1001–2999、`totalBookCount` 小于等于 0、`status` 用了未支持的字符串。

**处理**：按 [字段表](CONFIGURATION.md#33-支持字段) 校对类型与取值；单字段错误只跳过该字段，不会中断扫描。

### 2.3 修改封面后界面没变化

**原因**：缩略图不比侧车文件新，缓存未刷新。

**处理**：确认新封面文件的修改时间晚于旧缩略图；在系列详情页执行强制刷新，或删除 `config/cache` 下对应的 `series{Id}` 缩略图后重新扫描。详见 [配置参考 · 缓存与刷新](CONFIGURATION.md#43-缓存与刷新)。

### 2.4 合集没有出现

**原因**：

1. 媒体库「管理合集」开关关闭。
2. 侧车未写 `seriesGroup`，且文件内也没有 `SeriesGroup`。
3. 预期的合集来自文件内多个值，但侧车已写 `seriesGroup`，按规则覆盖而非合并。

**处理**：打开「管理合集」；按 [合集归属](CONFIGURATION.md#35-合集归属) 确认取值来源。

### 2.5 扫描提示「无法解析」的媒体

**原因**：目录中存在非漫画文件（图片、说明文件、压缩包命名异常）。

**处理**：`cover.*` 与 `folder.*` 已自动排除；其他辅助文件请移出库目录，或把目录加入库的排除规则。若为命名异常，按 Manga 规则调整文件名后重新扫描。

### 2.6 单卷系列没有继承外链

**原因**：库开关「继承网络链接与外部 ID」在既有库中默认为关闭（迁移写入 `false`），或该系列不满足单卷定义。

**处理**：在库设置中开启开关后重新扫描；确认系列为「一个卷、卷内一话、非特殊话」。见 [配置参考 · 库级开关](CONFIGURATION.md#2-库级开关)。

### 2.7 扫描后出现重复系列

**原因**：系列目录改名、`series.json` 写过 `name`（该字段被忽略但改名仍会造成重新识别）、或库目录同时包含新旧两份文件。

**处理**：删除重复条目后重新扫描；后续改名请在界面操作，并避免依赖 `name` 字段。

## 3. 界面与语言

### 3.1 语言列表里没有 Chinese (Custom by Rex)

**原因**：运行的不是本分叉镜像，或前端产物来自上游。

**处理**：确认系统页版本为 `Kavita Custom v1.0.0.0 (上游 0.9.1.4)`；确认镜像由本仓库构建，未使用上游镜像覆盖同名 tag。

### 3.2 切换中文后仍有英文

**原因**：该语言包不跟随上游更新，新版上游新增的键没有对应译文时会回退显示原键或英文。

**处理**：这属于已知限制，见 [定制功能说明 · 中文语言包](FEATURES.md#6-中文语言包)。可在仓库中补充 `zh_custom.json` 的缺失键后重新构建。

### 3.3 类型与标签仍被折叠

**原因**：分叉把折叠阈值从 3 调整为 999，若仍折叠，说明前端产物不是本分叉版本。

**处理**：清理浏览器缓存后硬刷新；仍无效则确认镜像构建来源。

### 3.4 外链图标显示为默认图标

**原因**：该站点不在内置图标列表内，服务端抓取 favicon 失败。

**处理**：内置图标覆盖 AniList、MyAnimeList、MangaBaka、bgm.tv / bangumi.tv、Hardcover、ComicBookRoundup、Google Books、OpenLibrary；其他站点依赖服务端抓取，网络受限时会回退默认图标，不影响链接跳转。

## 4. 版本与升级

### 4.1 系统页仍显示 0.9.1.4

**原因**：`BuildInfo.DisplayVersion` 未生效，或运行的仍是上游镜像。

**处理**：确认构建使用本仓库源码；`docker inspect` 查看镜像创建时间；重新执行 `docker build` 后 `docker compose up -d`。

### 4.2 升级后两个开关变成关闭

**原因**：数据库迁移对存量库写入默认值 `false`，这是设计行为。

**处理**：进入每个既有库的设置，按需重新开启。见 [配置参考 · 默认值与升级差异](CONFIGURATION.md#21-默认值与升级差异)。

### 4.3 升级后容器无法启动

**原因**：数据库迁移失败，或配置目录来自更高版本。

**处理**：查看 `config/logs/` 中的迁移错误；用升级前的备份恢复配置目录，再回退到旧镜像 tag。步骤见 [运维手册 · 回退](OPERATIONS.md#6-回退)。

### 4.4 能否直接换回官方镜像

**原因**：本分叉为 `Library` 表新增两列，上游不识别。

**处理**：不建议共用同一配置目录。用独立目录启动上游镜像，确认可用后再考虑数据迁移。见 [运维手册 · 回退到上游官方镜像](OPERATIONS.md#62-回退到上游官方镜像)。

## 5. 构建与发布

### 5.1 构建很慢

**原因**：首次构建需下载基础镜像、SDK 与 npm 依赖。

**处理**：后续构建会复用依赖层缓存，只有 `COPY` 之后的层会重跑。确认 `.dockerignore` 生效，避免把 `node_modules`、`_output` 传入上下文。

### 5.2 docker build 报前端依赖错误

**现象**：`npm ci` 失败或 Node 版本不兼容。

**原因**：`package-lock.json` 与 `package.json` 不一致，或基础镜像被改动。

**处理**：保持 Dockerfile 使用 `node:24-bookworm-slim` 与 `--legacy-peer-deps`；本地复现可在 `UI/Web/` 执行 `npm ci --legacy-peer-deps`。

### 5.3 改了源码但镜像内容没变

**原因**：构建缓存命中，或修改的文件被 `.dockerignore` 排除。

**处理**：执行 `docker build --no-cache -t kavita-custom:1.0.0.0 .`；确认被修改的路径不在忽略列表内。

### 5.4 docker push 报 denied

**原因**：未登录、仓库不存在，或镜像名与仓库名不一致。

**处理**：`docker login` 后确认镜像全名为 `<用户名>/<仓库名>:<tag>`，且该仓库已在 Docker Hub 创建。见 [构建指南 · 发布镜像](BUILD.md#5-发布镜像到-docker-hub)。

### 5.5 构建后仓库里出现 bin/obj 等目录

**原因**：直接调用了 `dotnet publish` 且未指定 `-o`，或用了上游 `build.sh`（输出在仓库内）。

**处理**：删除这些目录（它们已被 `.gitignore` 覆盖，不会提交），改用 `build-custom.sh`，产物固定写到仓库外的 `../_output`。

## 相关文档

- [快速开始](QUICKSTART.md) — 部署流程
- [配置参考](CONFIGURATION.md) — 开关、字段、运行参数
- [定制功能说明](FEATURES.md) — 行为与判定规则
- [构建指南](BUILD.md) — 构建与镜像发布
- [运维手册](OPERATIONS.md) — 备份、升级、回退
