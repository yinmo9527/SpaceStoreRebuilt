using PeterHan.PLib.Core;

namespace SpaceStore.Sell {
  /// <summary>
  /// 间歇泉按“口”卖，固定 100 币。卖掉会直接移除该间歇泉。
  ///
  /// v2.3.0 起会顺带清掉泉脚下的中子物质底座（见 <see cref="ClearNeutroniumBase"/>）。
  /// </summary>
  public sealed class GeyserSellable : Sellable {
    public const float GeyserPrice = 100f;

    /// <summary>底座相对泉本体的纵向偏移：正下方两行。从 70+ 个官方 POI 模板反推得到。</summary>
    private const int BaseDepth = 2;

    /// <summary>底座横向扫描范围。模板里实测最宽是 dx=-2..+2，留 1 格余量。</summary>
    private const int BaseHalfWidth = 3;

    /// <summary>
    /// 判定边界时朝地图边缘走的最大步数。
    /// 世界生成的围墙厚度是 <c>WorldBorderThickness ± WorldBorderRange</c>，
    /// 默认 10±6 = 最厚 16 格；这里取 24 留出余量，免得卡在临界值上。
    /// 只在“这格已经是中子物质”时才会走到，代价可忽略。
    /// </summary>
    private const int BorderProbeDistance = 24;

    public override void CountValue() {
      cachedValue = GeyserPrice;
    }

    /// <summary>
    /// 成交成功、对象即将被删除时清掉底座中子物质。
    ///
    /// 挂在 OnBeforeDelete 而不是重写 Sell()：Sell() 开头有“没有钱包就直接返回”的分支，
    /// 放在重写里会出现“没卖成却把底座挖了”的情况。
    /// </summary>
    protected override void OnBeforeDelete() {
      ClearNeutroniumBase(Grid.PosToCell(transform.position));
    }

    /// <summary>
    /// 把泉正下方的中子物质底座变成真空。
    ///
    /// 几何是从游戏自带模板反推的，不是猜的——扫描了全部含 Unobtanium 的 POI 模板：
    /// <code>
    ///   标准泉       dx = -1,0,1,2    dy = -1
    ///   潮汐泉       dx = -1,0,1      dy = -1
    ///   熔岩火山类   dx = -2..+2      dy = -1
    ///   钨火山(特例) dx = -1..+2      dy = -1，另有 2 格在 dy = -2
    /// </code>
    /// 所以扫 dy=-1..-2、dx=-3..+3 覆盖全部情况，多扫的格子因为“只删中子物质”
    /// 这个条件天然不会误伤普通岩石。
    ///
    /// 模板 y 轴向上为正（气体聚在 y=0..4、液体沉在 y=-4..2），与 grid 一致，
    /// 所以 dy=-1 就是泉的正下方。
    /// </summary>
    private static void ClearNeutroniumBase(int geyserCell) {
      try {
        if (!Grid.IsValidCell(geyserCell)) return;
        int gx, gy;
        Grid.CellToXY(geyserCell, out gx, out gy);

        int width = Grid.WidthInCells;
        int height = Grid.HeightInCells;

        for (var dy = -1; dy >= -BaseDepth; dy--) {
          for (var dx = -BaseHalfWidth; dx <= BaseHalfWidth; dx++) {
            var x = gx + dx;
            var y = gy + dy;
            // 先做坐标范围检查再换算 cell：XYToCell 对越界输入的行为没保证，
            // 抛异常会把整个清理循环打断，剩下的底座就留在原地了。
            if (x < 0 || y < 0 || x >= width || y >= height) continue;

            var cell = Grid.XYToCell(x, y);
            if (!Grid.IsValidCell(cell)) continue;

            var element = Grid.Element[cell];
            if (element == null || element.id != SimHashes.Unobtanium) continue;

            // 地图边界围墙也是中子物质，删了会在地图上留个洞，先排掉
            if (IsMapBorder(x, y)) continue;

            // 直接变真空：旧版转成沙子等于白送资源，这里改成真的消失
            SimMessages.ReplaceElement(cell, SimHashes.Vacuum, CellEventLogger.Instance.DebugTool, 0f);
          }
        }
      } catch (System.Exception e) {
        PUtil.LogExcWarn(e);
      }
    }

    /// <summary>
    /// 判断某一格是不是地图边界围墙的一部分。
    ///
    /// 世界生成的边界是一圈**连续**的中子物质（<c>DrawWorldBorder</c> +
    /// <c>impenetrable: Unobtanium</c>），而泉底座是孤立的一小片。
    /// 所以朝四个方向往地图边缘走：只要有一个方向**一路全是中子物质就走到了边缘**，
    /// 这格就属于围墙，不能删；底座往哪个方向走一两格就会撞到普通地形或空气。
    ///
    /// 之所以不用“离边缘多少格”来判断：各世界的 <c>WorldBorderThickness</c>
    /// 从 0 到 10 不等（TinyMagma 是 0，主世界是 10），写死一个距离要么漏保护、
    /// 要么把贴着边的泉底座一起保护掉。这个判据与厚度无关。
    /// </summary>
    private static bool IsMapBorder(int x, int y) {
      int width = Grid.WidthInCells;
      int height = Grid.HeightInCells;
      return ReachesEdge(x, y, -1, 0, width, height) ||
             ReachesEdge(x, y, 1, 0, width, height) ||
             ReachesEdge(x, y, 0, -1, width, height) ||
             ReachesEdge(x, y, 0, 1, width, height);
    }

    /// <summary>沿 (dx,dy) 方向走，中途全是中子物质且走到了地图边缘 → 属于围墙。</summary>
    private static bool ReachesEdge(int x, int y, int dx, int dy, int width, int height) {
      var cx = x;
      var cy = y;
      for (var step = 0; step < BorderProbeDistance; step++) {
        cx += dx;
        cy += dy;
        // 走出网格 = 到边缘了，且一路都是中子物质
        if (cx < 0 || cy < 0 || cx >= width || cy >= height) return true;

        var cell = Grid.XYToCell(cx, cy);
        if (!Grid.IsValidCell(cell)) return true;

        var element = Grid.Element[cell];
        if (element == null || element.id != SimHashes.Unobtanium) return false;
      }
      // 走满上限还没到边缘也没断开 —— 按非边界处理（边界最厚 10 < 16，正常到不了这里）
      return false;
    }
  }
}
