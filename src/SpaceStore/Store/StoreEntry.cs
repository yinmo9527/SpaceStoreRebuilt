using System;
using System.Collections.Generic;
using UnityEngine;
using PeterHan.PLib.Core;

namespace SpaceStore.Store {
  /// <summary>
  /// 商品分类，用于筛选页签。
  ///
  /// v2.3 起分得更细：材料按元素的物态拆成固 / 液 / 气，另外把原来混在
  /// “其他”里的工业制品、药品、仿生助推器、香料单独列出来。
  /// </summary>
  public enum StoreCategory {
    /// <summary>固体材料（矿石、金属、冰等）。</summary>
    MaterialSolid,
    /// <summary>液体材料（水、原油、熔融金属等）。</summary>
    MaterialLiquid,
    /// <summary>气体材料（氧气、氢气、天然气等）。</summary>
    MaterialGas,
    Food,
    Seed,
    Egg,
    Critter,
    /// <summary>工业制品：织物、外壳、电芯、研究数据盘等。</summary>
    Industrial,
    /// <summary>药品：药片、疫苗、辐射药。</summary>
    Medicine,
    /// <summary>仿生复制人的助推器。</summary>
    Booster,
    /// <summary>香料。</summary>
    Spice,
    Other
  }

  /// <summary>
  /// 计价单位。不同东西的“数量”含义完全不同：
  /// 材料按质量买（吨），种子按颗，蛋按枚，小动物按只，食物按份。
  /// 所有换算都收在这一层，UI 只负责显示和收集数字。
  /// </summary>
  public enum StoreUnit {
    Tonne,
    Portion,
    Seed,
    Egg,
    Critter,
    Piece
  }

  /// <summary>
  /// 一条可交易商品：把配置里的 id 解析成 prefab、图标、显示名与补给包。
  /// 解析失败的商品不会进入列表，而是记进 Catalog.Unresolved 统一上报。
  /// </summary>
  public sealed class StoreEntry {
    /// <summary>材料默认一次买 50 吨。</summary>
    public const float DefaultTonnes = 50f;

    private const float KgPerTonne = 1000f;

    public Tag Tag;
    public string Id;
    public string Name;
    public int Price;
    public int Quantity;
    public float SellPrice;
    public StoreCategory Category;
    public StoreUnit Unit;
    public Tuple<Sprite, Color> Sprite;
    public CarePackageInfo Package;

    /// <summary>配置里“一份”对应的游戏内数量：材料是 kg，其它是件数。</summary>
    public float PackAmount => Mathf.Max(1f, Quantity);

    /// <summary>每 1 个游戏单位的价格（材料 = 每 kg）。</summary>
    public float PricePerGameUnit => Price / PackAmount;

    /// <summary>输入框默认值：材料 50（吨），其它按配置份数。</summary>
    public string DefaultAmountText => Unit == StoreUnit.Tonne
      ? DefaultTonnes.ToString("0.##")
      : Mathf.Max(1, Quantity).ToString();

    public string UnitLabel {
      get {
        switch (Unit) {
          case StoreUnit.Tonne: return MyString.UI.STORE.UNIT_TONNE.ToString();
          case StoreUnit.Portion: return MyString.UI.STORE.UNIT_PORTION.ToString();
          case StoreUnit.Seed: return MyString.UI.STORE.UNIT_SEED.ToString();
          case StoreUnit.Egg: return MyString.UI.STORE.UNIT_EGG.ToString();
          case StoreUnit.Critter: return MyString.UI.STORE.UNIT_CRITTER.ToString();
          default: return MyString.UI.STORE.UNIT_PIECE.ToString();
        }
      }
    }

    /// <summary>界面上展示的单价：材料按吨，其它按件。</summary>
    public float DisplayUnitPrice => Unit == StoreUnit.Tonne
      ? PricePerGameUnit * KgPerTonne
      : PricePerGameUnit;

    /// <summary>把输入框里的数字换算成游戏内的数量（材料 吨 → kg）。</summary>
    public float ToGameAmount(float input) {
      return Unit == StoreUnit.Tonne ? input * KgPerTonne : input;
    }

    /// <summary>按输入数量算总价，向上取整，最低 1 币。</summary>
    public int CostFor(float input) {
      if (input <= 0f) return 0;
      return Math.Max(1, (int) Math.Ceiling(PricePerGameUnit * ToGameAmount(input)));
    }

    public string Describe() {
      var priceText = MyString.UI.STORE.UNIT_PRICE
        .Replace("{price}", DisplayUnitPrice.ToString("0.##"))
        .Replace("{unit}", UnitLabel);
      return Name + "\n" + priceText;
    }

    public static StoreUnit UnitFor(StoreCategory category) {
      switch (category) {
        case StoreCategory.MaterialSolid:
        case StoreCategory.MaterialLiquid:
        case StoreCategory.MaterialGas:
          return StoreUnit.Tonne;
        case StoreCategory.Food: return StoreUnit.Portion;
        case StoreCategory.Seed: return StoreUnit.Seed;
        case StoreCategory.Egg: return StoreUnit.Egg;
        case StoreCategory.Critter: return StoreUnit.Critter;
        default: return StoreUnit.Piece;
      }
    }

    /// <summary>
    /// 先按配置里显式写的 cat 归类（来自作者从游戏里反推出来的 items_db），
    /// 没写或写了不认识的再做运行时推断。这样用户自己的 store_*.json
    /// 就算不带 cat 字段也照样能用。
    /// </summary>
    public static StoreCategory Classify(string id, string cat, Tag tag, GameObject prefab) {
      var explicitCategory = FromConfig(cat, tag);
      if (explicitCategory.HasValue) return explicitCategory.Value;

      // 地质种子是本 mod 自建商品，名字也以 Seed 结尾，必须先排除
      if (id.StartsWith("Store_", StringComparison.Ordinal)) return StoreCategory.Other;
      if (id.StartsWith("Booster_", StringComparison.Ordinal)) return StoreCategory.Booster;

      var elementCategory = ElementCategory(tag);
      if (elementCategory.HasValue) return elementCategory.Value;

      if (EdiblesManager.GetFoodInfo(id) != null) return StoreCategory.Food;
      if (id.EndsWith("Seed", StringComparison.OrdinalIgnoreCase)) return StoreCategory.Seed;
      if (id.EndsWith("Egg", StringComparison.OrdinalIgnoreCase)) return StoreCategory.Egg;
      if (HasComponentNamed(prefab, "CreatureBrain")) return StoreCategory.Critter;
      if (HasComponentNamed(prefab, "MedicinalPill")) return StoreCategory.Medicine;
      return StoreCategory.Other;
    }

    /// <summary>配置里的 cat 字符串 → 分类。材料再按元素物态细分。</summary>
    private static StoreCategory? FromConfig(string cat, Tag tag) {
      if (string.IsNullOrEmpty(cat)) return null;
      switch (cat.Trim().ToLowerInvariant()) {
        case "material":
        case "materials":
          return ElementCategory(tag) ?? StoreCategory.MaterialSolid;
        case "food": return StoreCategory.Food;
        case "seed":
        case "seeds": return StoreCategory.Seed;
        case "egg":
        case "eggs": return StoreCategory.Egg;
        case "critter": return StoreCategory.Critter;
        case "industrial": return StoreCategory.Industrial;
        case "medicine": return StoreCategory.Medicine;
        case "booster": return StoreCategory.Booster;
        case "spice": return StoreCategory.Spice;
        case "other": return StoreCategory.Other;
        default: return null;
      }
    }

    /// <summary>把元素按 Solid / Liquid / Gas 归到三个材料页签。</summary>
    private static StoreCategory? ElementCategory(Tag tag) {
      var element = ElementLoader.GetElement(tag);
      if (element == null) return null;
      switch (element.state) {
        case Element.State.Solid: return StoreCategory.MaterialSolid;
        case Element.State.Liquid: return StoreCategory.MaterialLiquid;
        case Element.State.Gas: return StoreCategory.MaterialGas;
        default: return StoreCategory.MaterialSolid;
      }
    }

    /// <summary>
    /// 用类型名判断组件，而不是直接引用具体类——这样即使以后类被挪了
    /// 命名空间，也不会编译不过。
    /// </summary>
    private static bool HasComponentNamed(GameObject prefab, string typeName) {
      if (prefab == null) return false;
      foreach (var component in prefab.GetComponents<Component>())
        if (component != null && component.GetType().Name == typeName) return true;
      return false;
    }

    public static StoreEntry TryCreate(Config.StoreItemDef def, out string error) {
      error = null;
      try {
        var id = def.id;
        var tag = new Tag(id);
        var prefab = Assets.GetPrefab(tag);
        if (prefab == null) {
          error = "prefab 不存在";
          return null;
        }

        var category = Classify(id, def.cat, tag, prefab);
        var entry = new StoreEntry {
          Tag = tag,
          Id = id,
          Price = def.price,
          Quantity = def.quantity,
          Name = prefab.GetProperName(),
          Sprite = Def.GetUISprite(tag),
          Category = category,
          Unit = UnitFor(category),
          SellPrice = Config.ConfigLoader.SellPriceOf(tag),
          Package = new CarePackageInfo(tag.ToString(), def.quantity, null)
        };
        return entry;
      } catch (Exception e) {
        error = e.Message;
        PUtil.LogExcWarn(e);
        return null;
      }
    }
  }
}
