using System.Collections.Immutable;
using System.ComponentModel.DataAnnotations;
using System.Globalization;

namespace Global.Settings;

public static class GlobalSettings
{
    public static class AreaNames
    {
        public const string None = "";
        public const string Account = "Account";
        public const string GiftingGroup = "GiftingGroup";
        public const string Messages = "Messages";
        public const string Partners = "Partners";
        public const string Suggestions = "Suggestions";
    }

    private static readonly ImmutableList<string> CultureInfoNamesToAvoid = ["-Latn-", "-Cyrl-", "-POSIX", "Mong-", "-Arab-", "-0", "-1", "-2", "-3", "-4"];

    private static readonly IList<CultureInfo> AvailableCultures = CultureInfo.GetCultures(CultureTypes.SpecificCultures)
        .Where(x => x.Name.StartsWith("en") || x.ThreeLetterWindowsLanguageName != "ZZZ")
        .Where(x => !CultureInfoNamesToAvoid.Any(y => x.Name.Contains(y)))
        .ToList();

    public static IList<LocationSelectable> Locations => AvailableCultures
        .Select(x => x.CultureLocation())
        .OrderBy(x => !x.Name.StartsWith("en-"))
        .DistinctBy(x => x.Location)
        .OrderBy(x => x.Location)
        .ToList();

    public enum Gender
    {
        Other = 0,
        Female = 1,
        Male = 2
    }

    public enum AuditAction
    {
        Create = 0,
        Update = 1,
        Delete = 2,
        Archive = 3,
        View = 4
    }

    public enum YesNoNotSure
    {
        No = 1,
        Yes = 2,
        [Display(Name = "Not Sure Yet")]
        NotSure = 3
    }

    public const int YearChangeMonth = 2;
    public static int CurrentYear = DateTime.Today.Year - (YearChangeMonth > DateTime.Today.Month ? 1 : 0);

    public const string CenterFlexWrapContainer = "d-flex flex-wrap text-center justify-content-center align-content-center";
    public const string CenterFlexNoWrapContainer = "d-flex text-center justify-content-center align-items-center";
    public const string EvenSpacingFlexGroup = "d-flex flex-wrap justify-content-between text-center";
    public const string StandardPageWidth = "col-md-10 col-sm-11 col-12";
    public const string StandardGroupWidth = "col-xl-7 col-lg-8 col-md-10 col-sm-11 col-12";    
    public const string ModalGroupWidth = "col-xl-9 col-lg-10 col-md-12 col-12";
    public const string StandardFormGroup = $"form-group-ib {StandardGroupWidth} mb-3";
    public const string StandardFullWidthGridContainer = "ps-4 pe-4 col-12 col-lg-11 mb-2";
    public const string StandardCardWidth = "col-12 col-md-6 col-lg-4";
    public const string StandardAlertWidth = "col-xl-9 col-lg-10 col-md-11 col-12";

    public static readonly TimeSpan IdleTimeout = TimeSpan.FromMinutes(45);
}
