using System;
using System.Threading.Tasks;
using ChainFX;
using ChainFX.Web;

namespace ChainBox;

public class MainApp : FrameworkApp
{
    public const string
        BIZ = "www",
        IOT = "iot",
        RTC = "rtc";

    public static string
        BizUrl,
        IotUrl;


    public const short
        DPL_WWW = 1,
        DPL_IOT = 2,
        DPL_RTC = 4;

    static short deploy = DPL_WWW | DPL_IOT | DPL_RTC;

    public static bool IsMonoDeploy => deploy == (DPL_WWW | DPL_IOT | DPL_RTC);


    /// <summary>
    /// The entry point of the application
    /// </summary>
    /// <param name="args"></param>
    public static async Task Main(string[] args)
    {
        // var s = XWechatUtility.GetAccessToken();

        short dpl = 0;
        if (args.Contains(BIZ))
        {
            dpl |= DPL_WWW;
        }
        else if (args.Contains(IOT))
        {
            dpl |= DPL_IOT;
        }
        else if (args.Contains(RTC))
        {
            dpl |= DPL_RTC;
        }

        if (dpl > 0)
        {
            deploy = dpl;
        }

        const int CACHE_MAXAGE = 720; // 12 minutes

        // schedule
        EveryDayAt(new TimeOnly(10, 30), async () => { });

        // create the main service

        var profile = DeployIot ? WebServiceProfile.Telemetry : WebServiceProfile.Transact;
        var authority = CreateService<MainService>(string.Empty, profile: profile).Authority;

        BizUrl = GetUrl(BIZ, authority);
        IotUrl = GetUrl(IOT, authority);

        await StartAsync();
    }

    public static string GetUrl(string subdomain, string authority)
    {
        if (authority.StartsWith("localhost"))
        {
            return "http://" + authority;
        }
        else
        {
            if (IsMonoDeploy)
            {
                subdomain = "www";
            }
            return "https://" + subdomain + "." + authority;
        }
    }

    public static bool DeployWww => (deploy & DPL_WWW) == DPL_WWW;

    public static bool DeployIot => (deploy & DPL_IOT) == DPL_IOT;

    public static bool DeployRtc => (deploy & DPL_RTC) == DPL_RTC;
}