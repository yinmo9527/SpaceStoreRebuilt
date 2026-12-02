namespace SpaceStore.Goods {
  /// <summary>
  /// 不在 <see cref="Geyser"/> 组件扫描范围内、但同样应该能被地质种子生成、
  /// 也能被出售的特殊间歇泉。
  ///
  /// 为什么需要单独列名单：
  ///  - 潮汐泉（SmallReefGeyser）走的是自己的 SmallReefGeyserConfig，不挂
  ///    Geyser 组件，所以 <c>Assets.GetPrefabsWithComponent&lt;Geyser&gt;()</c> 扫不到它，
  ///    于是既不出现在地质种子的选择列表里，也不会被注入可回收组件（卖不掉）。
  ///  - 注意 prefab 标签是 PascalCase 的 <c>SmallReefGeyser</c>；本地化里的
  ///    <c>SMALLREEFGEYSER</c> 是 &lt;link&gt; 用的字符串键，直接当 Tag 用会查不到 prefab。
  ///
  /// 这份名单由地质种子侧屏和出售注入共用，改一处两边同步。
  /// </summary>
  public static class SpecialGeysers {
    public static readonly string[] PrefabIds = {
      "SmallReefGeyser"
    };
  }
}
