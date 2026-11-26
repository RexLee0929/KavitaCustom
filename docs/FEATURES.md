# 定制功能与使用指南

适用版本：Kavita Custom v1.0.0.0（上游 v0.9.1.4）。本文只描述本分叉相对上游新增或改变的行为；Kavita 原生功能请见 [上游 Wiki](https://wiki.kavitareader.com/)。部署路径、容器参数与构建方式见 [构建与部署指南](BUILD.md)。

## 1. MangaCustom 库类型

新建或编辑媒体库时，在库类型中选择 **Manga (Custom By Rex)**（枚举值 `MangaCustom = 6`）。该类型：

- 使用与 Manga 相同的文件名解析规则（`ParseMangaSeries` / `ParseMangaVolume` / `ParseMangaChapter`）。
- 允许 Archive 与 Images 文件类型，与 Manga 库的默认勾选一致。
- 启用本分叉的侧车元数据、单卷增强、外链图标与界面调整。
- 可选用 Mangabaka 作为元数据来源；AniList、MAL、MangaBaka 的 Scrobble 支持已覆盖该库类型（Kavita+ 相关能力仍取决于许可证）。

> 注意：MangaCustom 是一个**独立库类型**。已有 Manga 库不会自动获得这些增强，需要编辑库类型或新建库后重新扫描。

### 库级开关

在「媒体库设置」中，本分叉新增两个开关：

| 开关 | 代码字段 | 作用 |
| --- | --- | --- |
| 继承网络链接与外部 ID | `InheritWebLinksAndExternalIds` | 开启后，单卷系列会把卷文件（章节）的 WebLinks 与外部 ID 继承到系列；关闭则不继承。 |
| 单卷卷卡直达话页面 | `AutoOpenSingleChapter` | 开启后，卷内只有一话时点击卷卡直接进入话详情页，而不是卷详情页。 |

上游原有的「继承第一话的网络链接」（`InheritWebLinksFromFirstChapter`）仍保留；该开关为真时仍按上游逻辑继承。

**默认值提示**：实体类与新建库表单默认这两个开关为 `true`，但新增数据库列的迁移对已有库写入 `false`。因此从旧配置升级后，请打开库设置逐项确认，不要仅依赖界面默认状态。

## 2. series.json 系列侧车

侧车文件放在**系列目录**中（与 CBZ 文件同级），文件名固定为 `series.json`。只有 `MangaCustom` 库会读取它；若系列文件分布在多个目录，取第一个成功读到有效内容的目录。

### 支持字段

所有字段均可省略，键名大小写不敏感，允许 JSON 注释与尾逗号；字段格式错误或整个文件无法解析时，该文件会被忽略，不会中断扫描。

| 字段 | 类型 | 说明 |
| --- | --- | --- |
| `sortName` | string | 排序名，覆盖文件名/ComicInfo 推断。 |
| `localizedName` | string | 本地化名称。 |
| `summary` | string | 系列简介。 |
| `status` | string | `Ongoing` / `Hiatus` / `Completed` / `Cancelled` / `Ended`，也接受 `on_going`、`canceled`。 |
| `releaseYear` | number | 发行年份，仅接受 1001–2999。 |
| `language` | string | 语言代码，如 `zh`。 |
| `ageRating` | string | 与 ComicInfo.xml 相同的分级字符串。 |
| `publisher` | string | 出版社。 |
| `webLinks` | array | 外部链接；其中可解析出 AniList、MAL、ComicVine、MangaBaka、Hardcover 的 ID。 |
| `totalBookCount` | number | 总册数，仅接受大于 0 的值。 |
| `genres` | array | 类型标签。 |
| `tags` | array | 普通标签。 |
| `seriesGroup` | string 或 array | 合集/书单名称，详见下节。 |
| `people` / `authors` | object / array | 人物角色。`authors` 纯字符串数组视为 writer；`people` 支持 writer、artist/penciller/mangaka、coverArtist、translator、editor、character 等键。 |

示例：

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

### 优先级与合并规则

1. `series.json` 优先于 CBZ 内的 `ComicInfo.xml`，`ComicInfo.xml` 优先于文件名解析。
2. 每个字段仍遵守对应的锁定标记；用户在界面手动锁定的元数据不会被侧车覆盖。
3. `name` 字段**故意不应用**：侧车改名会导致下次扫描把系列识别为新系列，产生重复条目。
4. `people` 中出现的角色会**替换**该角色的现有人物列表，而不是追加。
5. 合集规则是例外：`series.json` 一旦写了 `seriesGroup`，它描述的是**整个系列**的归属，不再与系列内各 CBZ 的 `ComicInfo/SeriesGroup` 合并；只有侧车未写 `seriesGroup` 时，才回退读取文件内的值。合集写入仍受媒体库「管理合集」开关控制。

## 3. 封面侧车

系列目录中存在下列文件时，会按顺序取第一个作为**系列封面**：

`cover.jpg` → `cover.jpeg` → `cover.png` → `cover.webp` → `folder.jpg` → `folder.jpeg` → `folder.png` → `folder.webp`

- 仅对 `MangaCustom` 库生效，且系列封面未被用户锁定。
- 侧车封面优先于从章节推导出的封面；生成缩略图时会按 `series{系列Id}` 命名。
- 若目标缩略图不早于侧车文件的修改时间，且未强制刷新，则不会重复生成。
- 这些图片会从待解析文件列表中排除，避免扫描器报「无法解析」的媒体错误。

## 4. 单卷系列与元数据继承

本分叉将「单卷系列」定义为：**一个卷、且卷内只有一话、且该话不是特殊话**。这通常对应 `v01.cbz` 这类“卷文件本身就是一话”的命名方式。

- **系列继承**：开启「继承网络链接与外部 ID」后，单卷系列会把首话的 WebLinks 及外部 ID（AniList、MAL、MangaBaka、Hardcover、ComicVine）写入系列。多卷系列不会无条件继承。
- **卷级 ID 回写**：仅当某个卷恰好只有一话、且该话没有独立话号（非特殊话）时，才会把该话的外部 ID 同步到卷实体；多话卷的 ID 保持只在话上，避免归属歧义。
- **直达话页**：开启「单卷卷卡直达话页面」后，点击单话卷卡会通过 `replaceUrl` 直接跳转到话详情页；关闭时仍进入卷详情页。
- **卷页展示**：卷详情页在多话卷上也会聚合所有章节的 WebLinks（去重、按站点分组）；若卷内只有一话，详情页会改用该话的简介与元数据展示。

## 5. 界面与阅读细节

- **返回按钮**：系列、卷、话三个详情页的封面/标题上方均提供返回按钮，调用浏览器历史返回。
- **类型与标签完整展示**：话详情页、卷详情页与 metadata-detail 页的折叠阈值从 3 调整为 999，不再默认折叠大部分类型/标签。
- **外链图标本地化**：以下站点优先使用仓库内自带的图标，避免服务端抓取 favicon 失败（如 AniList、bgm.tv 的反爬）：AniList、MyAnimeList、MangaBaka、bgm.tv / bangumi.tv、Hardcover、ComicBookRoundup、Google Books、OpenLibrary。其他站点仍回退到服务端 favicon 接口。其中 bgm 图标为 32×32 透明背景。
- **同站点分组**：外链列表按域名分组显示，首次出现的域名决定组顺序，组内保持原有顺序。
- **标题渲染**：特殊话优先使用 ComicInfo 的真实标题而非文件名；占位卷名不再拼到标题前；`MangaCustom` 使用 manga 风格的“话”命名；无名话号出现在具名卷中时，会追加「单卷本」标识。

## 6. 中文语言包 `zh_custom`

- 前端 `UI/Web/src/assets/langs/zh_custom.json` 与后端 `Kavita.Server/I18N/zh_custom.json` 提供中文界面与服务端提示消息。
- 前端约 3792 个键基于英文源重新翻译；语言选择列表显示为 `Chinese (Custom by Rex)`。
- 选中该语言后，紧凑数字格式按中文习惯处理。
- 该语言包由本分叉独立维护，不会自动同步上游 Weblate 的后续译文；变基到新上游版本时需重新校对缺键与改键。

## 7. 稳定性修复

以下修复随分叉一并交付，主要影响 `MangaCustom` 库与人物页：

- 浏览人物与「已知作品」统计按 `SeriesId` 去重，避免系列被重复计数。
- 修复 browse-people 的 LINQ 翻译崩溃。
- `MangaCustom` 已加入元数据来源、Scrobble 支持表与相关字典，避免创建媒体库返回 400。
- 补齐 `MangaCustom` 在侧边栏图标、实体标题等穷举分支中的处理，避免编译错误。
- 替换 7 个上游失效翻译引用，改为直接中文文案。

## 8. 部署后验证清单

1. 访问 `http://localhost:5000`，确认系统页显示 `Kavita Custom v1.0.0.0 (上游 0.9.1.4)`。
2. 新建媒体库，类型选择 **Manga (Custom By Rex)**，库目录指向容器内的 `/comics`；新建库的两个开关默认开启，按需要确认。
3. 在某个系列目录中放入 `series.json`，并可选放 `cover.jpg` 作为系列封面，然后执行扫描；若侧车内容已被读取过且封面未更新，请使用强制刷新重新生成封面。
4. 在系列详情页检查封面、外链图标、合集归属与中文语言；打开单话卷卡验证是否直达话详情页。
5. 从旧配置升级的库，进入库设置逐项确认「继承网络链接与外部 ID」「单卷卷卡直达话页面」两个开关，因为迁移对已有库写入的是 `false`。
