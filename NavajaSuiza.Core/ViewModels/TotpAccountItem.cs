using CommunityToolkit.Mvvm.ComponentModel;
using NavajaSuiza.Core.Models;

namespace NavajaSuiza.Core.ViewModels;

/// <summary>Cuenta 2FA en pantalla con su código actual y la cuenta atrás.</summary>
public partial class TotpAccountItem : ObservableObject
{
    public TotpAccountItem(TotpAccount account)
    {
        Account = account;
    }

    public TotpAccount Account { get; }

    public string DisplayName => Account.DisplayName;

    [ObservableProperty]
    public partial string Code { get; set; } = "------";

    [ObservableProperty]
    public partial int SecondsRemaining { get; set; }

    [ObservableProperty]
    public partial double Progress { get; set; }
}
