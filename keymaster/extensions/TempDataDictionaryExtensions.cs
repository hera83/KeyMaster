using Microsoft.AspNetCore.Mvc.ViewFeatures;

namespace keymaster.Extensions;

/// <summary>Korte beskeder til næste side efter Post/Redirect/Get. Vises af &lt;km-flash /&gt; i layoutet.</summary>
public static class TempDataDictionaryExtensions
{
    public const string SuccessKey = "flash.success";
    public const string ErrorKey = "flash.error";

    public static void SetSuccess(this ITempDataDictionary tempData, string message) => tempData[SuccessKey] = message;

    public static void SetError(this ITempDataDictionary tempData, string message) => tempData[ErrorKey] = message;

    public static string? TakeSuccess(this ITempDataDictionary tempData) => tempData[SuccessKey] as string;

    public static string? TakeError(this ITempDataDictionary tempData) => tempData[ErrorKey] as string;
}
