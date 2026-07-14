# 派罗物流路线规划器

面向 Windows 的《星际公民》派罗星系多站物流路线工具。

## 功能

- 当前派罗 13 个主要空间站清单
- 任意选择起点、终点和多个任务站；起点或终点可设为“无”并由系统自动决定
- 使用动态规划计算访问全部所选站点的最短顺序
- 使用纵向路线时间线显示每个站点、中文名、航段箭头和距离（Gm / 万公里）
- 显示 UEX 4.8.3 的外部货运电梯（Loading Dock）状态
- 多任务 SCU 总货量与飞船剩余容量计算
- 深色高对比度界面

## 构建

需要 .NET 8 SDK（Windows）：

```powershell
dotnet build -c Release
dotnet publish -c Release -r win-x64 --self-contained false -p:PublishSingleFile=true
```

## 数据说明

站点口径参考 Star Citizen Wiki 的 Pyro system 空间站清单。13 个主要空间站之间的 78 条组合已使用 UEX `terminals_distances` 站点距离逐条核对；废墟空间站到煤气灯空间站采用 4.8.3 LIVE 游戏星图实测的 105.09 Gm。

外部货运电梯状态按 UEX 4.8.3 `terminals` 数据中的 `has_loading_dock` 字段核对：Orbituary、Checkmate、Gaslight、Ruin Station、Megumi Refueling 与 Stanton Gateway（Pyro）为有，其余 7 个主要站为无。
