# 变更日志

本文件记录 Kavita Custom 分叉自身的变更。上游基线为 Kavita v0.9.1.4（仓库中的 grafted 提交 `879b8b7`）；括号内为对应分叉提交的短哈希。日期采用 git 提交日期。

版本规则：`ForkVersion` 第 3 位在重新基于新上游版本时递增，第 4 位用于分叉自身改动，前两位保留给主版本里程碑。`AssemblyVersion` 始终跟随上游版本，以保证数据库迁移判断正确。

## [1.0.0.0] - 2026-11-26

### 新增

- 分叉版本体系：新增 `BuildInfo.ForkVersion` 与 `BuildInfo.UpstreamVersion`，系统页显示 `Kavita Custom v1.0.0.0 (上游 0.9.1.4)`；程序集版本保持 `0.9.1.4`。（`a7bdd4c`）
- `MangaCustom` 库类型：按 Manga 规则解析，接入元数据来源、Scrobble 支持表、侧边栏图标、实体标题等分支；文件类型默认 Archive + Images。（`b13a705`、`ab95d6c`、`d167dbf`）
- `series.json` 系列侧车：支持排序名、本地化名、简介、状态、年份、语言、分级、出版社、外链、总册数、类型/标签、人物角色等字段，优先级高于 ComicInfo.xml 与文件名，并遵守字段锁定。（`b13a705`）
- 合集支持：`seriesGroup` 可写为逗号分隔字符串或数组；侧车有值时作为整个系列的合集归属，不再与 CBZ 内的 `SeriesGroup` 合并；无侧车值时回退到文件。（`0505180`，此前 `8cdd0b0` 已回滚）
- 封面侧车：系列目录中的 `cover.*` / `folder.*`（jpg/jpeg/png/webp）作为系列封面，优先于章节推导封面；这些图片不再作为漫画文件参与解析。（`67861f7`）
- 中文语言包 `zh_custom`：前端全量翻译与后端 I18N 消息，语言列表显示 `Chinese (Custom by Rex)`；紧凑数字按中文习惯处理。（`0fcb323`、`1a2a3d8`、`bcb67bc`、`ff158d7`）
- 外链本地图标：AniList、MAL、MangaBaka、bgm.tv/bangumi.tv、Hardcover、ComicBookRoundup、Google Books、OpenLibrary 使用仓库内图标；bgm 图标改为 32×32 透明背景。（`67861f7`、`f9cba95`）
- 同站点外链分组：卷页、详情标签页、系列外部评分组件按域名分组展示链接。（`13080cc`）
- 库级开关：新增「继承网络链接与外部 ID」与「单卷卷卡直达话页面」，并随数据库迁移加入 `Library` 表。（`67861f7`）

### 变更

- 单卷元数据继承收敛：开启库开关后，单卷系列继承首话的 WebLinks 与外部 ID；多卷系列不再无条件继承。（`f9cba95`）
- 卷级外部 ID 回写仅在「卷内恰好一话且该话无独立话号」时执行，避免多话卷的归属歧义。（`f9cba95`）
- 单话卷卡在开关开启时直接跳转到话详情页，使用 `replaceUrl` 替换当前历史记录。（`67861f7`）
- 卷详情页在多话卷上也聚合所有章节的外链并去重；卷内仅一话时，详情页改用该话的简介与元数据。（`f9cba95`）
- 话详情页、卷详情页与 metadata-detail 页的类型/标签折叠阈值由 3 改为 999，默认完整展示。（`67861f7`、`13080cc`）
- 系列、卷、话详情页增加返回按钮。（`f9cba95`、`922cae0`）
- 标题渲染：特殊话优先使用 ComicInfo 标题，占位卷名不再前缀到标题；`MangaCustom` 的无话号章节在具名卷下追加「单卷本」标识。（`67861f7`）
- 语言显示名由通用文件名改为 `Chinese (Custom by Rex)`。（`ab95d6c`）
- 构建脚本改为仓库根目录下的 `build-custom.sh`：仅在缺少 `node_modules` 时执行 `npm ci --legacy-peer-deps`，前端构建后覆盖 `wwwroot`，产物输出到仓库外的 `../_output`；默认 linux-x64，可指定其他 RID。（`8311edd`）
- 仓库改为纯源码树：移除上游 CI 配置与发布产物，新增 `.dockerignore` 排除依赖、构建产物、配置与数据库；Docker 镜像改为从源码多阶段构建。（`8311edd`、`ff60397`）
- `docker-compose.yml` 收敛为单一纯启动配置：只声明镜像、容器名 `kavita`、端口、挂载与健康检查，不含 `build` 段，镜像由 `docker build`、`docker load` 或镜像仓库提供；默认挂载统一为 `/opt/kavita/comics` 与 `/opt/kavita/config`，`TZ=Asia/Shanghai`；不再提供 `docker-compose.reference.yml`。（`ea58807`，后续精简）

### 修复

- 人物相关统计按 `SeriesId` 去重，修复系列被重复计数。（`aa3d6bf`）
- 修复 browse-people 的 LINQ 翻译崩溃。（`ab95d6c`）
- 将 `MangaCustom` 加入元数据来源、Scrobble 支持表与相关字典，修复创建媒体库返回 400。（`ab95d6c`）
- 补齐 `MangaCustom` 在侧边栏图标、实体标题等穷举分支中的处理，修复编译错误。（`d167dbf`）
- 替换 7 个上游失效翻译引用为直接中文文案。（`ff158d7`）
- 外部 ID 解析支持以空格分隔的 WebLinks 字符串。（`b13a705`）
- Dockerfile 改为从源码目录复制 `appsettings.json`（publish 输出不含该文件），并将 apphost `Kavita.Server` 改名为 `Kavita`。（`ff60397`）
- 将配置目录与数据库文件加入 `.gitignore` 与 `.dockerignore`，避免本地配置、数据库和日志被提交或进入构建上下文。（`374a18f`）

### 文档

- 新增分叉版 `README.md`、`docs/FEATURES.md`、`docs/BUILD.md` 与本文件，统一版本口径、侧车字段、库开关默认值与构建/镜像流程；后续补全容器路径约定、Linux 宿主机目录准备与推送 Docker Hub 步骤，并为功能文档增加部署后验证清单。（`8311edd`、`ea58807`、`c13113f`）
- 文档按用途拆分：快速开始独立为 `docs/QUICKSTART.md`，配置项集中到 `docs/CONFIGURATION.md`，新增 `docs/OPERATIONS.md`、`docs/FAQ.md` 与索引 `docs/README.md`；`README.md` 精简为项目定位、能力摘要与文档导航，`docs/FEATURES.md` 只保留行为与边界，`docs/BUILD.md` 聚焦源码构建、镜像构建与镜像发布。
- 新增 `docs/releases/v1.0.0.0.md` 发行说明，面向使用者汇总本版亮点、安装命令、兼容性与已知限制，版本号、镜像 tag 与平台口径与正文保持一致，可直接作为 GitHub Releases 正文；文档索引与首页在版本相关位置给出入口。
