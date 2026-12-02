using PeterHan.PLib.Core;
using PeterHan.PLib.UI;
using TMPro;

namespace SpaceStore.UI {
  /// <summary>
  /// 搜索框封装。
  ///
  /// PLib 的 PTextField 只暴露了 OnTextChanged，没有“回车提交”的回调。
  /// 但它在 Build 之后会真实生成一个 KInputTextField（继承自 TMP_InputField），
  /// 所以用 AddOnRealize 拿到实际控件，直接挂 TMP_InputField 的 onSubmit 即可。
  /// 不去反射游戏的私有类型，也就不怕游戏改 KInputTextField 的内部实现。
  /// </summary>
  public static class SearchField {
    /// <summary>
    /// 给一个已经配置好的 PTextField 挂上回车提交。
    /// </summary>
    /// <param name="field">目标输入框（尚未 Build）。</param>
    /// <param name="onSubmit">按下回车时回调，参数是当前文本。</param>
    public static PTextField WithSubmit(this PTextField field, System.Action<string> onSubmit) {
      return field.AddOnRealize(realized => {
        if (realized == null || onSubmit == null) return;

        // 输入控件可能挂在根节点，也可能挂在子节点，用 InChildren 两种情况都能取到
        var input = realized.GetComponentInChildren<TMP_InputField>(true);
        if (input == null) {
          PUtil.LogWarning("Space Store: 搜索框没有找到 TMP_InputField，回车搜索不可用");
          return;
        }

        // TMP_InputField 只在 SingleLine / MultiLineSubmit 两种模式下派发 onSubmit；
        // MultiLineNewline 会把回车吃掉变成换行。搜索框本来就该是单行，这里兜底纠正一下。
        if (input.lineType == TMP_InputField.LineType.MultiLineNewline) {
          input.lineType = TMP_InputField.LineType.SingleLine;
          PUtil.LogDebug("Space Store: 搜索框原来是多行换行模式，已改成单行以便回车提交");
        }

        input.onSubmit.AddListener(text => onSubmit(text));
      });
    }
  }
}
