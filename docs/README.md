# 文档目录

本目录收录 Kavita Custom v1.0.0.0（上游 Kavita v0.9.1.4）的使用与维护文档。所有文档以 Ubuntu 24.04、Bash、Docker 为默认环境，容器内路径固定为 `/comics`、`/kavita/config`，端口 `5000`。

## 按目的选择

| 我的目的 | 文档 | 内容 |
| --- | --- | --- |
| 把服务跑起来 | [快速开始](QUICKSTART.md) | 环境准备、构建镜像、`docker run`、compose、首次验证 |
| 改开关、写 `series.json`、放封面 | [配置参考](CONFIGURATION.md) | 库级开关、侧车字段、容器参数 |
| 搞清楚某个功能怎么判定 | [定制功能说明](FEATURES.md) | 与上游的差异、生效条件、已知限制 |
| 自己编译或分发镜像 | [构建指南](BUILD.md) | 源码构建、Docker 镜像、推送 Docker Hub |
| 备份、升级、回退 | [运维手册](OPERATIONS.md) | 数据布局、备份恢复、版本切换、安全建议 |
| 排查具体报错 | [常见问题](FAQ.md) | 按现象、原因、处理组织 |

## 推荐阅读路径

**首次部署**

1. [快速开始](QUICKSTART.md) 第 1–4 节完成部署。
2. [配置参考](CONFIGURATION.md) 第 2–4 节建库、放侧车、核对开关。
3. [定制功能说明 · 验证清单](FEATURES.md#9-验证清单) 逐项确认效果。

**长期维护**

1. [运维手册](OPERATIONS.md) 建立备份与升级流程。
2. [构建指南](BUILD.md) 掌握镜像构建与 tag 管理。
3. [常见问题](FAQ.md) 作为故障时的第一入口。

**二次开发**

1. [定制功能说明](FEATURES.md) 了解现有改动范围。
2. [构建指南](BUILD.md) 第 2 节搭建本地编译环境。
3. [变更日志](../CHANGELOG.md) 查看每项改动对应的提交。

## 文档列表

| 文件 | 说明 |
| --- | --- |
| [QUICKSTART.md](QUICKSTART.md) | 从零到可访问的最短路径，含每步的预期结果 |
| [CONFIGURATION.md](CONFIGURATION.md) | 配置项参考手册：开关、字段、路径、环境变量 |
| [FEATURES.md](FEATURES.md) | 定制功能的行为说明与边界 |
| [BUILD.md](BUILD.md) | 源码构建、镜像构建、镜像发布 |
| [OPERATIONS.md](OPERATIONS.md) | 备份、升级、回退、日志、安全 |
| [FAQ.md](FAQ.md) | 常见问题的现象、原因与处理 |
| [releases/v1.0.0.0.md](releases/v1.0.0.0.md) | 当前版本的发行说明，可直接作为 GitHub Releases 正文 |

### 版本说明

| 版本 | 文件 | 发布日期 |
| --- | --- | --- |
| v1.0.0.0 | [releases/v1.0.0.0.md](releases/v1.0.0.0.md) | 2026-11-26 |

发行说明面向使用者，只写亮点、安装命令、兼容性与已知限制，不列提交哈希。每个版本新增一个文件，不覆盖旧版本；版本列表与文件保持一致。

## 术语

| 术语 | 含义 |
| --- | --- |
| 系列 / Series | 一部作品，对应一个文件夹 |
| 卷 / Volume | 系列下的一册，通常对应一个 CBZ |
| 话 / Chapter | 卷内的一个章节；单行本场景下与卷一一对应 |
| 单卷系列 | 一个卷、卷内只有一话、且该话不是特殊话的系列 |
| 侧车 / Sidecar | 与漫画文件同目录的元数据或封面文件，如 `series.json`、`cover.jpg` |
| 合集 / Collection | 由 `seriesGroup` 建立的跨系列分组，与书单（Reading List）不同 |
| `MangaCustom` | 本分叉新增的库类型，界面显示为 `Manga (Custom By Rex)` |

## 编写约定

- 每份文档开头标明适用版本、目标读者与本文范围，结尾列出相关文档。
- 章节使用阿拉伯数字编号，最长两级（`1.`、`1.1`）。
- 命令统一使用 Bash 代码块，宿主机路径示例统一为 `/opt/kavita/...`。
- 版本口径统一为 `Kavita Custom v1.0.0.0 (上游 0.9.1.4)`，不简写为 `1.0.0.0`。
- 配置项的取值与默认值只写在 [配置参考](CONFIGURATION.md)，其他文档链接过去，避免同一事实多处维护。

## 相关文档

- [项目首页](../README.md)
- [变更日志](../CHANGELOG.md)
