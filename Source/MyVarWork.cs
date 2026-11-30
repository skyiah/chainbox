using System.Threading.Tasks;
using ChainFX.Web;

namespace ChainBox;

[MyAuthorize]
[Ux("个人账号／订单")]
public class MyVarWork : WebWork
{
    [Ux("我的消费", status: 1), Tool(Modal.Anchor)]
    public async Task @default(WebContext wc)
    {
    }
}