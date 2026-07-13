# 派罗物流路线规划器

面向 Windows 的《星际公民》派罗星系多站物流路线工具。

## 功能

- 当前派罗空间站清单（13 个常用站 + 3 个特殊站）
- 任意选择起点、终点和多个途经站
- 使用动态规划计算访问全部所选站点的最短顺序
- 使用纵向路线时间线显示每个站点、中文名、航段箭头和距离（Gm / 万公里）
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

3 个焰联特殊设施没有可用的站点距离记录：`PYAM-SUPVISR-3-4` 与 `PYAM-SUPVISR-3-5` 分别使用 Bloom L4/L5 的轨道距离，`PYAM-EXHANG-0-1` 使用其靠近 Pyro 恒星的位置估算。由于游戏更新和星图状态可能变化，特殊设施距离用于路线比较，不应视为实时精确读数。
