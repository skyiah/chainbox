using ChainFX;
using ChainFX.Web;

namespace ChainBox;

[UserAuthenticate]
public class MyWork : WebWork
{
    protected override void OnCreate(object state)
    {
        // id of either current user or the specified
        CreateVarWork<MyVarWork>((prin, key) => key?.ToInt() ?? ((User)prin).id);
    }

    public void @default(WebContext wc)
    {
        wc.GivePage(200, h => { h.ALERT("😥 该功能尚未启用", "随着平台的内容增长，人工智能助理的帮助就会越来越大"); }, true, 720, title: "我的智能助理");
    }
}