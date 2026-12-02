using System.Collections.Generic;
using UnityEngine;

namespace SpaceStore.UI {
  /// <summary>
  /// 把动作推迟到下一帧执行。
  ///
  /// 为什么需要它：文本框的回车事件是在输入控件自己的事件派发过程中触发的，
  /// 如果在这个回调里直接销毁并重建整个对话框，等于在事件派发途中拆掉派发者，
  /// Unity 会报 "object of type ... has been destroyed" 一类错误。
  /// 推迟一帧既避开了这个时序问题，用户也完全感知不到。
  /// </summary>
  public sealed class DeferredAction : MonoBehaviour {
    private static DeferredAction host;
    private readonly Queue<System.Action> pending = new Queue<System.Action>();

    /// <summary>下一帧执行。会自动建一个常驻的宿主对象。</summary>
    public static void Run(System.Action action) {
      if (action == null) return;
      if (host == null) {
        var go = new GameObject("SpaceStore.DeferredAction");
        Object.DontDestroyOnLoad(go);
        host = go.AddComponent<DeferredAction>();
      }
      host.pending.Enqueue(action);
    }

    private void Update() {
      // 只处理本帧开始时已经在队列里的，避免新排进来的动作把这一帧拉长
      var count = pending.Count;
      for (var i = 0; i < count; i++) {
        var action = pending.Dequeue();
        try {
          action();
        } catch (System.Exception e) {
          PeterHan.PLib.Core.PUtil.LogExcWarn(e);
        }
      }
    }
  }
}
