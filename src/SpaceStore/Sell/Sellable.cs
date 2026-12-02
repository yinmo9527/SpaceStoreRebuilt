using System.Collections.Generic;
using SpaceStore.Economy;
using UnityEngine;

namespace SpaceStore.Sell {
  /// <summary>
  /// 可回收物的基类。挂在 prefab 上，物品被造出来时自动登记；
  /// 右键菜单里出现“卖 出”按钮，刷子工具也认它。
  /// </summary>
  public class Sellable : KMonoBehaviour {
    private static readonly List<Sellable> Registry = new List<Sellable>();

    private static readonly EventSystem.IntraObjectHandler<Sellable> OnRefreshUserMenuDelegate =
      new EventSystem.IntraObjectHandler<Sellable>((component, data) =>
        component.OnRefreshUserMenu(data));

    protected float cachedValue;

    public virtual bool CanSell => true;

    /// <summary>每次询问都重算：一堆矿石的质量会随搬运变化，缓存会导致报价过期。</summary>
    public float Value {
      get {
        CountValue();
        return cachedValue;
      }
    }

    public static IEnumerable<Sellable> AtCell(int cell) {
      for (var i = Registry.Count - 1; i >= 0; i--) {
        var sellable = Registry[i];
        if (sellable == null) {
          Registry.RemoveAt(i);
          continue;
        }
        if (sellable.gameObject == null || !sellable.isActiveAndEnabled) continue;
        if (Grid.PosToCell(sellable.transform.position) != cell) continue;
        // 被容器装着 / 被复制人携带的东西不卖。
        //
        // 为什么不能只看世界坐标：Storage.Store 不会把物品设成容器的子对象
        // （已用 IL 核对，Store 里没有 SetParent 也没有 SetActive），
        // 而是调用 Pickupable.UpdateCachedCellFromStoragePosition 把物品的格子
        // 缓存成容器所在格。所以容器里的东西和地上的东西在世界坐标上分不开。
        if (IsStored(sellable.gameObject)) continue;
        yield return sellable;
      }
    }

    /// <summary>
    /// 判定对象是否正被某个 Storage 装着——储物箱、驿站、复制人身上的电池/氧气罐都算。
    /// 自由放在地上的物品返回 false。
    ///
    /// 用 <c>Pickupable.storage</c>：这是 ONI 自己用来表达“这个物品当前归哪个容器管”的
    /// 公开属性。物品被存入时由 OnStore 赋值、被取出时由 RemovedFromStorage 复位
    /// （两处都确认会走 set_storage）。用它比看世界坐标可靠——容器里的物品格子会被
    /// 缓存成容器所在格（Pickupable.UpdateCachedCellFromStoragePosition），坐标上分不开。
    ///
    /// 为什么不用“往上找父对象里的 Storage”：Storage.Store 不调 SetParent，
    /// 物品不是容器的子对象，往上找找不到。
    /// </summary>
    private static bool IsStored(GameObject go) {
      var pickupable = go.GetComponent<Pickupable>();
      return pickupable != null && pickupable.storage != null;
    }

    protected override void OnSpawn() {
      base.OnSpawn();
      if (!Registry.Contains(this)) Registry.Add(this);
      Subscribe((int) GameHashes.RefreshUserMenu, OnRefreshUserMenuDelegate);
    }

    protected override void OnCleanUp() {
      Registry.Remove(this);
      base.OnCleanUp();
    }

    protected virtual void OnRefreshUserMenu(object data) {
      if (!CanSell || IsStored(gameObject)) return;
      var value = Value;
      if (value <= 0f) return;

      Game.Instance.userMenu.AddButton(gameObject, new KIconButtonMenu.ButtonInfo(
        "action_move_to_storage",
        MyString.UI.SELL.TITLE,
        Sell,
        tooltipText: MyString.UI.SELL.TOOL_TIP
          .Replace("{coin}", value.ToString("0.00"))
          .Replace("{item}", gameObject.GetProperName())));
    }

    public virtual void Sell() {
      // 兜底：即使有别的调用路径绕过 AtCell，也不允许卖掉容器/复制人里的东西
      if (IsStored(gameObject)) return;

      var wallet = CoinWallet.Get();
      var value = Value;
      if (wallet == null || value <= 0f) return;

      wallet.Earn(value);
      if (PopFXManager.Instance != null) {
        PopFXManager.Instance.SpawnFX(PopFXManager.Instance.sprite_Resource,
          $"{MyString.UI.COIN_NAME} {value:0.00}", transform, Vector3.zero);
      }
      OnBeforeDelete();
      gameObject.DeleteObject();
    }

    /// <summary>
    /// 真正要删除对象之前调用，且只在**成交成功**之后调用。
    ///
    /// 子类在这里做“顺带清理”。之所以不直接在 Sell() 里做：Sell() 开头有
    /// “没有钱包 / 报价为 0 就直接返回”的分支，如果清理写在重写方法里先执行，
    /// 会出现“没卖成却把东西清掉了”的情况。
    /// </summary>
    protected virtual void OnBeforeDelete() {
    }

    public virtual void CountValue() {
    }
  }
}
