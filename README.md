# Kavita Custom

> 基于 Kavita v0.9.1.4 的中文定制分叉，当前版本 **Kavita Custom v1.0.0.0**。
> 由 Rex 维护，不是 Kareadita 官方发布。上游项目：<https://github.com/Kareadita/Kavita>

Kavita Custom 保留 Kavita 的服务端与阅读器能力，针对中文漫画、单行本与 CBZ 库补充了定制库类型、系列级侧车元数据、中文语言包，以及若干阅读与展示细节优化。

## 核心能力

| 能力 | 说明 |
| --- | --- |
| MangaCustom 库类型 | 界面显示为 `Manga (Custom By Rex)`，沿用 Manga 的文件名解析规则，并启用本分叉的全部增强 |
| `series.json` 侧车 | 系列级元数据写在系列目录，优先级高于 CBZ 内的 `ComicInfo.xml` 与文件名；`seriesGroup` 决定整个系列的合集归属 |
| 封面侧车 | `cover.*` / `folder.*` 作为系列封面，且不再被当作待解析的漫画文件 |
| 单卷增强 | 单卷系列可继承首话的外链与外部 ID；单卷卷卡可直达话详情页 |
| 中文语言包 | 内置 `zh_custom`，覆盖前端界面与后端提示消息，语言列表显示 `Chinese (Custom by Rex)` |
| 界面细节 | 系列/卷/话详情页提供返回按钮，类型与标签完整展示，外链图标本地化并按站点分组 |

每项能力的生效条件、判定规则与已知限制见 [定制功能说明](docs/FEATURES.md)；字段取值与开关位置见 [配置参考](docs/CONFIGURATION.md)。

## 快速开始

环境要求：Ubuntu 24.04，已安装 Docker 与 Compose 插件。

```bash
git clone https://github.com/RexLee0929/KavitaCustom.git
cd KavitaCustom
docker build -t kavita-custom:1.0.0.0 .
```

`docker-compose.yml` 只负责启动容器，不参与镜像构建。编辑该文件，把 `image` 与两个 `volumes` 的宿主机路径改为实际值，再启动：

```bash
docker compose up -d
```

完整的部署流程——环境准备、`docker run` 方式、compose 用法、初始化验证、推送镜像到 Docker Hub——见 **[快速开始](docs/QUICKSTART.md)**。

首次访问 `http://<服务器IP>:5000` 创建管理员账号后，新建类型为 `Manga (Custom By Rex)` 的媒体库并指向 `/comics`；侧车文件与开关配置见 [配置参考](docs/CONFIGURATION.md)，扫描后的验证清单见 [定制功能说明](docs/FEATURES.md#9-验证清单)。

## 文档

| 文档 | 内容 | 适用场景 |
| --- | --- | --- |
| [快速开始](docs/QUICKSTART.md) | 从零到可访问的完整步骤，含每步预期结果 | 首次部署 |
| [配置参考](docs/CONFIGURATION.md) | 库级开关、`series.json` 字段、封面侧车、容器参数 | 调整行为、编写元数据 |
| [定制功能说明](docs/FEATURES.md) | 与上游的差异、生效条件、已知限制 | 了解或验证功能 |
| [构建指南](docs/BUILD.md) | 源码构建、Docker 镜像、发布到 Docker Hub | 自行编译或分发 |
| [运维手册](docs/OPERATIONS.md) | 备份恢复、升级回退、日志与安全 | 长期维护 |
| [常见问题](docs/FAQ.md) | 按现象、原因、处理组织 | 排查报错 |
| [发行说明](docs/releases/v1.0.0.0.md) | 本版亮点、安装命令、兼容性、已知限制 | 发布与分发 |
| [变更日志](CHANGELOG.md) | 每项改动与对应提交 | 追溯改动 |

完整的文档索引与阅读路径见 [docs/README.md](docs/README.md)。

## 版本与平台

- 系统页显示 `Kavita Custom v1.0.0.0 (上游 0.9.1.4)`；本版发行说明见 [docs/releases/v1.0.0.0.md](docs/releases/v1.0.0.0.md)。
- `AssemblyVersion` 保持 `0.9.1.4`，因为它参与数据库迁移的版本判断；变基到新上游版本时需要同步更新。
- 分叉版本号第 3 位用于上游变基，第 4 位用于分叉自身修改。
- Docker 镜像仅构建 `linux/amd64`；本地发布脚本默认 `linux-x64`，其他架构未验证。
- 本分叉为 `Library` 表新增两列，数据库迁移对已有库写入 `false`。从旧配置升级后，需在库设置中确认两个定制开关，详见 [配置参考](docs/CONFIGURATION.md#21-默认值与升级差异) 与 [运维手册 · 升级](docs/OPERATIONS.md#5-升级)。

## 与上游的关系

本分叉基于 Kavita v0.9.1.4，仅维护与中文漫画库相关的定制，不跟随上游的每个提交。上游功能与使用说明请参考 [Kavita Wiki](https://wiki.kavitareader.com/)。

- 本分叉的定制问题、构建与部署问题请在本仓库反馈。
- 上游已有的 Bug 请提交至 [Kareadita/Kavita](https://github.com/Kareadita/Kavita/issues)。
- 从本分叉回退到上游镜像的注意事项见 [运维手册](docs/OPERATIONS.md#62-回退到上游官方镜像)。

## 许可

沿用上游的 **GPL-3.0** 许可，许可证全文见 [LICENSE](LICENSE)。
