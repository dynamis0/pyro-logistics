# 派罗物流路线规划器

面向 Windows 的《星际公民》派罗星系多站物流路线工具。

## 功能

- 当前派罗空间站清单（13 个常用站 + 4 个特殊/小行星站）
- 任意选择起点、终点和多个途经站
- 使用动态规划计算访问全部所选站点的最短顺序
- 显示每一航段和总距离（Gm / 万公里）
- 多任务 SCU 总货量与飞船剩余容量计算
- 深色高对比度界面

## 构建

需要 .NET 8 SDK（Windows）：

```powershell
dotnet build -c Release
dotnet publish -c Release -r win-x64 --self-contained false -p:PublishSingleFile=true
```

## 数据说明

站点口径参考 Star Citizen Wiki 的 Pyro system 空间站清单。距离以 4.8 LIVE 的 UEX 轨道距离为主；站点缺少直接距离时使用所属天体或拉格朗日点距离。由于天体运动和游戏更新，界面中的距离用于路线比较与规划，不应视为实时精确读数。
