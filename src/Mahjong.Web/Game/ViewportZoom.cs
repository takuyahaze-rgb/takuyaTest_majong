using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace Mahjong.Web.Game;

/// <summary>
/// スマホで入力欄を押したときに、ブラウザが勝手に拡大した画面を元の倍率に戻す(合言葉の欄を閉じた・入れたとき)。
/// 画面の設定 viewport に一瞬 maximum-scale=1 を足して戻す。入力欄の字は 16px 以上にして、そもそも拡大されにくくしている。
/// </summary>
public static class ViewportZoom
{
    /// <summary>入力欄 <paramref name="input"/> から離れてキーボードを閉じ、倍率を元に戻す(入力欄がもう無ければ倍率だけ戻す)。</summary>
    public static async Task ResetAsync(IJSRuntime js, ElementReference input)
    {
        try { await js.InvokeVoidAsync("HTMLElement.prototype.blur.call", input); }
        catch (Exception e) when (e is JSException or InvalidOperationException) { }
        try
        {
            var meta = await js.InvokeAsync<IJSObjectReference>("document.querySelector", "meta[name=viewport]");
            string content = await js.InvokeAsync<string>("Reflect.get", meta, "content");
            if (content.Contains("maximum-scale", StringComparison.Ordinal)) return;   // 戻している途中
            await js.InvokeVoidAsync("Reflect.set", meta, "content", content + ", maximum-scale=1.0");
            await Task.Delay(400);
            await js.InvokeVoidAsync("Reflect.set", meta, "content", content);
        }
        catch (JSException) { }
    }
}
