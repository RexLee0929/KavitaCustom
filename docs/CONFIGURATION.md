# 配置参考

适用版本：Kavita Custom v1.0.0.0（上游 Kavita v0.9.1.4）
读者：需要调整库行为、编写侧车元数据或修改容器运行参数的管理员

本文是所有可配置项的参考手册，只说明「有哪些配置、怎么填、生效条件」。功能的行为动机与判定规则见 [定制功能说明](FEATURES.md)，部署步骤见 [快速开始](QUICKSTART.md)。

## 目录

1. [配置分层](#1-配置分层)
2. [库级开关](#2-库级开关)
3. [series.json 系列侧车](#3-seriesjson-系列侧车)
4. [封面侧车](#4-封面侧车)
5. [容器运行参数](#5-容器运行参数)
6. [应用配置文件](#6-应用配置文件)

## 1. 配置分层

| 层级 | 位置 | 影响范围 | 修改方式 |
| --- | --- | --- | --- |
| 应用配置 | `/kavita/config/appsettings.json` | 全局：端口、数据库连接、日志级别 | 首次启动自动生成，修改后重启容器 |
| 库配置 | Web 界面「媒体库设置」 | 单个媒体库：库类型、扫描规则、两个定制开关 | Web 界面 |
| 系列侧车 | 系列目录下的 `series.json` | 单个系列的元数据与合集归属 | 编辑文件后重新扫描 |
| 封面侧车 | 系列目录下的 `cover.*` / `folder.*` | 单个系列的封面 | 放入文件后刷新封面 |

系列与卷、话的元数据也可来自 CBZ 内的 `ComicInfo.xml`。三者的优先级为：侧车文件 > `ComicInfo.xml` > 文件名解析，详见 [3.4](#34-优先级与合并规则)。

## 2. 库级开关

本分叉为 `Library` 表新增两个开关，位置在「媒体库设置」中，仅在库类型为 `Manga (Custom By Rex)` 时具有完整效果。

| 界面名称 | 代码字段 | 开启后行为 |
| --- | --- | --- |
| 继承网络链接与外部 ID | `InheritWebLinksAndExternalIds` | 单卷系列把首话的 WebLinks 与外部 ID 写入系列；关闭则不继承 |
| 单卷卷卡直达话页面 | `AutoOpenSingleChapter` | 卷内只有一话时，点击卷卡直接进入话详情页 |

### 2.1 默认值与升级差异

| 场景 | 默认值 | 说明 |
| --- | --- | --- |
| 实体类字段 | `true` | 新建对象时的初始值 |
| 新建库表单 | `true` | 界面复选框默认勾选 |
| 已有库（数据库迁移） | `false` | 新增列对存量行写入 `false` |

因此从旧配置升级后，两个开关在既有库中实际是**关闭**状态，需要进入库设置逐项确认。新建库不受此影响。

### 2.2 与上游开关的关系

上游的「继承第一话的网络链接」（`InheritWebLinksFromFirstChapter`）仍然保留。该开关为真时按上游逻辑继承；本分叉新增的开关只控制「单卷系列继承 WebLinks 与外部 ID」这一更窄的行为，两者互不替代。

## 3. series.json 系列侧车

### 3.1 位置与读取范围

- 文件名固定为 `series.json`，放在**系列目录**中，与 CBZ 文件同级。
- 仅 `MangaCustom` 库读取该文件，其他库类型忽略。
- 若一个系列的文件分布在多个目录，取**第一个**成功读到有效内容的目录，不做跨目录合并。

```
/comics
└── 新世纪福音战士
    ├── series.json
    ├── cover.jpg
    ├── v01.cbz
    └── v02.cbz
```

### 3.2 解析容错

- 所有字段均可省略，省略的字段回退到 `ComicInfo.xml` 或文件名推断。
- 键名大小写不敏感。
- 允许 JSON 注释与尾逗号。
- 单个字段格式非法时只跳过该字段；整个文件无法解析时忽略该文件，扫描继续进行，不会中断。

### 3.3 支持字段

| 字段 | 类型 | 取值与限制 |
| --- | --- | --- |
| `sortName` | string | 排序名，覆盖文件名与 ComicInfo 推断 |
| `localizedName` | string | 本地化名称 |
| `summary` | string | 系列简介 |
| `status` | string | `Ongoing`、`Hiatus`、`Completed`、`Cancelled`、`Ended`；也接受 `on_going`、`canceled` |
| `releaseYear` | number | 仅接受 1001–2999，超出范围的值被忽略 |
| `language` | string | 语言代码，如 `zh` |
| `ageRating` | string | 与 `ComicInfo.xml` 相同的分级字符串 |
| `publisher` | string | 出版社 |
| `webLinks` | array | 外部链接数组；可从中解析 AniList、MAL、ComicVine、MangaBaka、Hardcover 的 ID |
| `totalBookCount` | number | 总册数，仅接受大于 0 的值 |
| `genres` | array | 类型标签 |
| `tags` | array | 普通标签 |
| `seriesGroup` | string 或 array | 合集/书单名称，规则见 [3.5](#35-合集归属) |
| `people` | object | 人物角色，键包括 `writer`、`artist` / `penciller` / `mangaka`、`coverArtist`、`translator`、`editor`、`character` 等 |
| `authors` | array | 纯字符串数组，等价于 `people.writer` |

`name` 字段**故意不生效**：侧车改名会让下次扫描把系列识别为新系列，从而产生重复条目。需要改显示名时使用 `localizedName`，或在界面中锁定后手动修改。

### 3.4 优先级与合并规则

1. `series.json` > `ComicInfo.xml` > 文件名解析。
2. 每个字段仍遵守界面上的锁定标记，用户手动锁定的元数据不会被侧车覆盖。
3. `people` 中出现的角色会**替换**该角色的现有人物列表，不是追加。
4. 合集归属是例外，见下一节。

### 3.5 合集归属

- `series.json` 一旦写了 `seriesGroup`，它描述的是**整个系列**的归属，不再与系列内各 CBZ 的 `ComicInfo/SeriesGroup` 合并。
- 只有侧车未写 `seriesGroup` 时，才回退读取文件内的值。
- 合集写入仍受媒体库「管理合集」开关控制；该开关关闭时，侧车中的 `seriesGroup` 不会建立合集。

字符串与数组两种写法等价，数组表示同时归入多个合集：

```json
{ "seriesGroup": "EVA 系列" }
{ "seriesGroup": ["EVA 系列", "经典机甲"] }
```

### 3.6 完整示例

```json
{
  "sortName": "新世纪福音战士",
  "localizedName": "新世纪福音战士",
  "summary": "系列简介",
  "status": "Completed",
  "releaseYear": 1995,
  "language": "zh",
  "ageRating": "Teen",
  "publisher": "Kadokawa",
  "webLinks": ["https://bgm.tv/subject/1", "https://anilist.co/manga/2"],
  "totalBookCount": 6,
  "genres": ["科幻", "剧情"],
  "tags": ["4koma"],
  "seriesGroup": ["EVA 系列", "经典机甲"],
  "people": {
    "writer": ["庵野秀明"],
    "artist": ["贞本义行"]
  }
}
```

### 3.7 常见错误

| 现象 | 原因 | 处理 |
| --- | --- | --- |
| 侧车完全不生效 | 库类型不是 `MangaCustom`，或文件名不是 `series.json` | 确认库类型与文件名 |
| 只有部分字段生效 | 字段类型不对，或值超出允许范围 | 按 [3.3](#33-支持字段) 校对类型与取值 |
| 改了 `name` 但标题没变 | `name` 字段被故意忽略 | 改用 `localizedName` |
| 合集数量与预期不符 | 侧车写了 `seriesGroup`，覆盖了文件内的值 | 二者只能取其一，按 [3.5](#35-合集归属) 选择 |
| 扫描后出现重复系列 | 某次扫描前修改了系列名或目录结构 | 侧车不写 `name`，改名后重新扫描并清理重复条目 |

## 4. 封面侧车

### 4.1 文件名优先级

系列目录中存在下列文件时，按顺序取**第一个**作为系列封面：

`cover.jpg` → `cover.jpeg` → `cover.png` → `cover.webp` → `folder.jpg` → `folder.jpeg` → `folder.png` → `folder.webp`

### 4.2 生效条件

- 仅对 `MangaCustom` 库生效。
- 系列封面未被用户锁定；已锁定的封面不会被侧车替换。
- 侧车封面优先于从章节推导出的封面，缩略图按 `series{系列Id}` 命名。
- 这些图片会从待解析文件列表中排除，不会产生「无法解析的媒体」错误。

### 4.3 缓存与刷新

若目标缩略图不早于侧车文件的修改时间，且未强制刷新，则不会重复生成。替换封面后若界面未变化：

1. 确认新文件的修改时间晚于旧缩略图。
2. 在系列详情页使用强制刷新，或删除 `config/cache` 下对应的 `series{Id}` 缩略图后重新扫描。

## 5. 容器运行参数

### 5.1 固定路径与端口

| 容器内路径/端口 | 用途 | 是否必须持久化 |
| --- | --- | --- |
| `/comics` | 漫画库根目录 | 否，宿主机原始文件即数据源 |
| `/kavita/config` | 配置、数据库、备份、日志、缓存 | **是**，升级与重建容器必须沿用 |
| `5000` | Web 服务端口 | 否，可映射到任意宿主机端口 |

### 5.2 环境变量

| 变量 | 镜像默认值 | 说明 |
| --- | --- | --- |
| `TZ` | `UTC` | 容器时区；建议设为 `Asia/Shanghai`，影响日志与任务时间 |
| `DOTNET_RUNNING_IN_CONTAINER` | `true` | 镜像内置，无需手动设置 |
| `PUID` / `PGID` | 不生效 | 入口脚本中的相关逻辑已被上游注释，容器固定以 root 运行 |

### 5.3 挂载建议

- 两个挂载点都用绝对路径，且不要指向同一个目录。
- 漫画目录可以只读挂载，但保留读写可避免个别文件权限导致的读取失败。
- 配置目录建议放在 SSD 上：数据库写入较频繁，机械盘或网络盘会明显拖慢扫描。

### 5.4 compose 文件约定

仓库只有一份 `docker-compose.yml`，定位是**启动模板**：只声明镜像、容器名、端口、挂载与健康检查，不含 `build` 段，也不参与镜像构建。

| 项目 | 值 | 说明 |
| --- | --- | --- |
| `image` | `kavita-custom:1.0.0.0` | 需与本地镜像 tag 或仓库地址一致 |
| `container_name` | `kavita` | 与 `docker run --name kavita` 相同，二者不能并存 |
| `ports` | `5000:5000` | 左侧可按需修改 |
| `volumes` | `/opt/kavita/comics`、`/opt/kavita/config` | 按实际部署修改宿主机路径 |
| `TZ` | `Asia/Shanghai` | 时区 |
| `healthcheck` | `/api/health` | 与镜像内置检查一致 |

镜像更新后无需改 compose，重新构建并执行 `docker compose up -d` 即可，compose 会因镜像 ID 变化重建容器。

## 6. 应用配置文件

- 路径：`/kavita/config/appsettings.json`。
- 首次启动时，若该文件不存在，入口脚本从镜像内 `/tmp/config/appsettings.json` 复制生成。
- 文件包含端口、数据库路径与日志等全局设置。修改后需重启容器生效。
- 该文件属于持久化数据，升级前随配置目录一起备份，详见 [运维手册 · 备份与恢复](OPERATIONS.md#4-备份与恢复)。

## 相关文档

- [定制功能说明](FEATURES.md) — 各配置项对应的行为与判定规则
- [快速开始](QUICKSTART.md) — 首次部署的完整命令
- [构建指南](BUILD.md) — 镜像构建与发布
- [运维手册](OPERATIONS.md) — 备份、升级、回退
- [常见问题](FAQ.md) — 配置不生效时的排查
