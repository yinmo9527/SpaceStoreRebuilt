using System;

namespace SpaceStore.Config {
  /// <summary>
  /// 一条商店商品。id / price / quantity 三个字段名与旧版 JSON 完全一致，
  /// 旧配置可以直接沿用。v2.3 新增可选的 cat 字段（分类提示），
  /// 缺省时由运行时按游戏数据推断，所以老配置不带它也不会出错。
  /// </summary>
  public sealed class StoreItemDef {
    public string id;
    public int price;
    public int quantity;
    /// <summary>可选分类提示：material / food / seed / egg / critter / industrial / medicine / booster / spice。</summary>
    public string cat;

    public StoreItemDef(string id, int price, int quantity, string cat = null) {
      this.id = id;
      this.price = price;
      this.quantity = quantity;
      this.cat = cat;
    }
  }
}
